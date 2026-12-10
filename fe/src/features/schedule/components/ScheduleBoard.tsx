// ScheduleBoard.tsx — phần thân trang Lịch của một bản: tab ngày + lưới + cột "Chưa xếp" + ngăn kéo phiên, và kéo thả
// (@dnd-kit) ở bản nháp:
//   bắt đầu kéo → lấy ô gợi ý (BR71) → tô xanh / đỏ; rê lên tab ngày ~0,5 giây → sang ngày đó;
//   thả vào ô → đặt phiên (vị trí vi phạm vẫn lưu — BR70, báo + Hoàn tác); thả vào cột "Chưa xếp" → bỏ xếp.
// Màn hẹp (điện thoại): danh sách theo ngày, chỉ xem (đặc tả mục 13).
import { useRef, useState } from "react";
import { App, Badge, Button, Card, Col, Flex, List, Row, Tabs, Typography, theme } from "antd";
import {
  DndContext,
  DragOverlay,
  MeasuringStrategy,
  PointerSensor,
  useDroppable,
  useSensor,
  useSensors,
  type CollisionDetection,
  type DragEndEvent,
  type DragOverEvent,
  type DragStartEvent,
} from "@dnd-kit/core";
import { useTranslation } from "react-i18next";
import { getTrackColorByIndex } from "@/features/sessions/trackColors";
import { getErrorMessage } from "@/i18n/errorMessage";
import {
  getDayTabId,
  minutesToPx,
  parseCellId,
  parseDayTabId,
  ROW_HEIGHT,
  UNPLACED_ZONE_ID,
} from "../gridLayout";
import { usePlacementOptions } from "../hooks/usePlacementOptions";
import { usePlaceSession, useUnplaceSession } from "../hooks/useScheduleMutations";
import { getSessionCardStyle } from "../sessionCardStyle";
import {
  formatPlacement,
  getDayLabel,
  getSessionTitle,
  getViolatingSessionIds,
  getViolationTexts,
} from "../scheduleText";
import type { PlacementRequest, ScheduleItem, ScheduleVersionDetail } from "../types";
import { ScheduleGrid } from "./ScheduleGrid";
import { SessionDrawer } from "./SessionDrawer";
import { UnplacedPanel } from "./UnplacedPanel";

type ScheduleBoardProps = {
  conferenceId: string;
  detail: ScheduleVersionDetail;
  isEditable: boolean;
  isNarrow: boolean;
};

// Rê lên tab ngày bao lâu thì chuyển ngày (đặc tả mục 13).
const DAY_TAB_HOVER_MS = 500;

export function ScheduleBoard({ conferenceId, detail, isEditable, isNarrow }: ScheduleBoardProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const { message } = App.useApp();
  const language = i18n.language;
  const [activeDayId, setActiveDayId] = useState<string | null>(null);
  const [selectedSessionId, setSelectedSessionId] = useState<string | null>(null);
  const [draggingSessionId, setDraggingSessionId] = useState<string | null>(null);
  const [overId, setOverId] = useState<string | null>(null);
  const dayHoverTimer = useRef<number | null>(null);
  const optionsQuery = usePlacementOptions(conferenceId, detail.id, draggingSessionId);
  const placeSession = usePlaceSession(conferenceId, detail.id);
  const unplaceSession = useUnplaceSession(conferenceId, detail.id);
  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 5 } }));

  // ---------- DỮ LIỆU VẼ ----------

  // Ngày đang xem: ngày đã chọn (còn tồn tại) hoặc ngày đầu.
  let activeDay = detail.days[0] ?? null;
  for (const day of detail.days) {
    if (day.id === activeDayId) {
      activeDay = day;
    }
  }

  const trackColors = new Map<string, string>();
  for (const track of detail.tracks) {
    trackColors.set(track.id, getTrackColorByIndex(track.colorIndex));
  }

  const itemsBySession = new Map<string, ScheduleItem>();
  const unplacedItems: ScheduleItem[] = [];
  const movedFromTexts = new Map<string, string>();
  for (const item of detail.items) {
    itemsBySession.set(item.sessionId, item);
    if (!item.placement) {
      unplacedItems.push(item);
    }
    if (item.basePlacement) {
      movedFromTexts.set(
        item.sessionId,
        formatPlacement(item.basePlacement, detail.days, detail.rooms, language),
      );
    }
  }

  const violatingSessionIds = getViolatingSessionIds(detail);
  const draggingItem = draggingSessionId ? (itemsBySession.get(draggingSessionId) ?? null) : null;

  // Ô gợi ý theo ngày; ngày còn ô hợp lệ có chấm xanh ở tab.
  const dragCells = draggingSessionId ? (optionsQuery.data?.cells ?? []) : null;
  const dayIdsWithValidCell = new Set<string>();
  for (const cell of dragCells ?? []) {
    if (cell.codes.length === 0) {
      dayIdsWithValidCell.add(cell.dayId);
    }
  }

  // ---------- KÉO THẢ ----------

  // Ô đích = cột dưới con trỏ + hàng ở mép trên thẻ đang kéo (collisionRect): phiên thả đúng chỗ BTC nhìn thấy
  // mép trên. Tab ngày và cột "Chưa xếp" chỉ xét con trỏ.
  const detectDropTarget: CollisionDetection = ({
    droppableContainers,
    droppableRects,
    pointerCoordinates,
    collisionRect,
  }) => {
    if (!pointerCoordinates) {
      return [];
    }

    const topEdgeY = collisionRect.top + ROW_HEIGHT / 2;
    for (const container of droppableContainers) {
      const rect = droppableRects.get(container.id);
      if (!rect) {
        continue;
      }

      const probeY = parseCellId(String(container.id)) ? topEdgeY : pointerCoordinates.y;
      const isInside =
        pointerCoordinates.x >= rect.left &&
        pointerCoordinates.x <= rect.right &&
        probeY >= rect.top &&
        probeY <= rect.bottom;
      if (isInside) {
        return [{ id: container.id }];
      }
    }

    return [];
  };

  function clearDayHoverTimer() {
    if (dayHoverTimer.current !== null) {
      window.clearTimeout(dayHoverTimer.current);
      dayHoverTimer.current = null;
    }
  }

  function handleDragStart(event: DragStartEvent) {
    const sessionId = event.active.data.current?.sessionId;
    if (typeof sessionId === "string") {
      setDraggingSessionId(sessionId);
      setSelectedSessionId(null);
    }
  }

  function handleDragOver(event: DragOverEvent) {
    const nextOverId = event.over ? String(event.over.id) : null;
    setOverId(nextOverId);
    clearDayHoverTimer();

    // Rê lên tab ngày khác: đợi một chút rồi chuyển, phiên vẫn đang kéo.
    const hoveredDayId = nextOverId ? parseDayTabId(nextOverId) : null;
    if (hoveredDayId && hoveredDayId !== activeDay?.id) {
      dayHoverTimer.current = window.setTimeout(() => {
        setActiveDayId(hoveredDayId);
        dayHoverTimer.current = null;
      }, DAY_TAB_HOVER_MS);
    }
  }

  function handleDragEnd(event: DragEndEvent) {
    clearDayHoverTimer();
    const item = draggingItem;
    setDraggingSessionId(null);
    setOverId(null);
    if (!item || !event.over) {
      return;
    }

    const targetId = String(event.over.id);
    const cell = parseCellId(targetId);
    if (cell) {
      const isSamePlace =
        item.placement?.dayId === cell.dayId &&
        item.placement.startTime === cell.startTime &&
        item.placement.roomId === cell.roomId;
      if (!isSamePlace) {
        moveSession(item, cell);
      }
      return;
    }

    if (targetId === UNPLACED_ZONE_ID && item.placement) {
      unplaceSession.mutate(item.sessionId, {
        onError: (failure) => void message.error(getErrorMessage(t, failure)),
      });
    }
  }

  function handleDragCancel() {
    clearDayHoverTimer();
    setDraggingSessionId(null);
    setOverId(null);
  }

  // Đặt phiên; vi phạm thì vẫn lưu nhưng báo kèm nút Hoàn tác (về chỗ cũ / bỏ xếp lại).
  function moveSession(item: ScheduleItem, target: PlacementRequest) {
    const previous = item.placement;
    placeSession.mutate(
      { sessionId: item.sessionId, placement: target },
      {
        onSuccess: (updated) => {
          const violationTexts = getViolationTexts(t, updated, item.sessionId, language);
          if (violationTexts.length === 0) {
            return;
          }

          const messageKey = `placed-${item.sessionId}`;
          void message.open({
            key: messageKey,
            type: "warning",
            duration: 8,
            content: (
              <span>
                {t("schedule.savedWithViolation", {
                  session: getSessionTitle(item, language),
                  violations: violationTexts.join("; "),
                })}{" "}
                <Button
                  type="link"
                  size="small"
                  onClick={() => {
                    message.destroy(messageKey);
                    undoMove(item.sessionId, previous);
                  }}
                >
                  {t("schedule.undo")}
                </Button>
              </span>
            ),
          });
        },
        onError: (failure) => void message.error(getErrorMessage(t, failure)),
      },
    );
  }

  function undoMove(sessionId: string, previous: ScheduleItem["placement"]) {
    const onError = (failure: unknown) => void message.error(getErrorMessage(t, failure));
    if (previous) {
      placeSession.mutate(
        {
          sessionId,
          placement: {
            dayId: previous.dayId,
            startTime: previous.startTime,
            roomId: previous.roomId,
          },
        },
        { onError },
      );
    } else {
      unplaceSession.mutate(sessionId, { onError });
    }
  }

  // Lý do của ô đang rê chuột tới (thay Tooltip — 100+ ô mà Tooltip nào cũng vẽ thì nặng).
  let overCellText: string | null = null;
  const overCell = overId ? parseCellId(overId) : null;
  if (overCell && dragCells) {
    for (const cell of dragCells) {
      if (
        cell.dayId === overCell.dayId &&
        cell.startTime === overCell.startTime &&
        cell.roomId === overCell.roomId
      ) {
        let roomName = "";
        for (const room of detail.rooms) {
          if (room.id === cell.roomId) {
            roomName = room.name;
          }
        }
        const reasons = cell.codes.map((code) => `${code}: ${t(`schedule.codes.${code}`)}`);
        overCellText = `${cell.startTime} · ${roomName} — ${
          reasons.length > 0 ? reasons.join(", ") : t("schedule.drag.valid")
        }`;
      }
    }
  }

  // ---------- VẼ ----------

  const selectedItem = selectedSessionId ? (itemsBySession.get(selectedSessionId) ?? null) : null;
  const drawer = selectedItem && (
    <SessionDrawer
      key={`${detail.id}-${selectedItem.sessionId}`}
      conferenceId={conferenceId}
      detail={detail}
      item={selectedItem}
      isEditable={isEditable && !isNarrow}
      onClose={() => setSelectedSessionId(null)}
    />
  );

  // Điện thoại: danh sách theo ngày, chỉ xem
  if (isNarrow) {
    return (
      <Flex vertical gap="middle">
        {unplacedItems.length > 0 && (
          <Typography.Text type="warning">
            {t("schedule.unplacedTitle", { count: unplacedItems.length })}:{" "}
            {unplacedItems.map((item) => getSessionTitle(item, language)).join(", ")}
          </Typography.Text>
        )}
        {detail.days.map((day) => (
          <Card key={day.id} size="small" title={getDayLabel(day, language)}>
            <List
              dataSource={detail.items
                .filter((item) => item.placement?.dayId === day.id)
                .sort((first, second) =>
                  (first.placement?.startTime ?? "").localeCompare(
                    second.placement?.startTime ?? "",
                  ),
                )}
              renderItem={(item) => (
                <List.Item onClick={() => setSelectedSessionId(item.sessionId)}>
                  <Flex vertical>
                    <Typography.Text strong>
                      {violatingSessionIds.has(item.sessionId) && (
                        <Typography.Text type="danger">! </Typography.Text>
                      )}
                      {getSessionTitle(item, language)}
                    </Typography.Text>
                    <Typography.Text type="secondary">
                      {item.placement &&
                        formatPlacement(item.placement, detail.days, detail.rooms, language)}
                    </Typography.Text>
                  </Flex>
                </List.Item>
              )}
            />
          </Card>
        ))}
        <Typography.Text type="secondary">{t("schedule.phoneNote")}</Typography.Text>
        {drawer}
      </Flex>
    );
  }

  return (
    <DndContext
      sensors={sensors}
      collisionDetection={detectDropTarget}
      measuring={{ droppable: { strategy: MeasuringStrategy.Always } }}
      onDragStart={handleDragStart}
      onDragOver={handleDragOver}
      onDragEnd={handleDragEnd}
      onDragCancel={handleDragCancel}
    >
      <Row gutter={[16, 16]}>
        {/* Lưới theo ngày */}
        <Col xs={24} xl={18}>
          <Card size="small" styles={{ body: { paddingTop: 0 } }}>
            <Tabs
              activeKey={activeDay?.id}
              onChange={setActiveDayId}
              items={detail.days.map((day) => ({
                key: day.id,
                label: (
                  <DayTabLabel
                    dayId={day.id}
                    label={getDayLabel(day, language)}
                    hasValidCell={dayIdsWithValidCell.has(day.id)}
                  />
                ),
              }))}
            />
            {/* Mọi ngày đều được vẽ, chỉ hiện ngày đang xem: chuyển tab khi đang kéo thì khối đang kéo (ở ngày
                cũ) vẫn còn trong trang — @dnd-kit huỷ lần kéo nếu khối nguồn biến mất. */}
            {detail.days.map((day) => (
              <div key={day.id} style={{ display: day.id === activeDay?.id ? undefined : "none" }}>
                <ScheduleGrid
                  day={day}
                  rooms={detail.rooms}
                  items={detail.items}
                  trackColors={trackColors}
                  violatingSessionIds={violatingSessionIds}
                  movedFromTexts={movedFromTexts}
                  selectedSessionId={selectedSessionId}
                  isEditable={isEditable}
                  dragCells={
                    day.id === activeDay?.id && dragCells
                      ? dragCells.filter((cell) => cell.dayId === day.id)
                      : null
                  }
                  onSelectSession={setSelectedSessionId}
                />
              </div>
            ))}

            {/* Chú thích */}
            <Flex gap="middle" wrap style={{ marginTop: token.marginSM }}>
              {draggingSessionId ? (
                <Typography.Text strong>
                  {overCellText ?? t("schedule.drag.legend")}
                </Typography.Text>
              ) : (
                <Typography.Text type="secondary">{t("schedule.legend")}</Typography.Text>
              )}
            </Flex>
          </Card>
        </Col>

        {/* Cột chưa xếp */}
        <Col xs={24} xl={6}>
          <UnplacedPanel
            items={unplacedItems}
            trackColors={trackColors}
            isEditable={isEditable}
            isDraggingPlaced={Boolean(draggingItem?.placement)}
            onSelectSession={setSelectedSessionId}
          />
        </Col>
      </Row>

      {/* Thẻ đi theo con trỏ khi kéo: cao theo thời lượng như khối trên lưới */}
      <DragOverlay dropAnimation={null}>
        {draggingItem && (
          <div
            style={{
              ...getSessionCardStyle(
                draggingItem.trackId
                  ? (trackColors.get(draggingItem.trackId) ?? token.colorTextQuaternary)
                  : token.colorTextQuaternary,
                token.colorBgContainer,
                token.colorBorder,
              ),
              width: 180,
              height: minutesToPx(draggingItem.durationMinutes) - 2,
              boxShadow: token.boxShadow,
              cursor: "grabbing",
            }}
          >
            <Typography.Text strong style={{ fontSize: token.fontSizeSM }}>
              {getSessionTitle(draggingItem, language)}
            </Typography.Text>
          </div>
        )}
      </DragOverlay>

      {drawer}
    </DndContext>
  );
}

// ---------- NHÃN TAB NGÀY (vùng thả để chuyển ngày khi đang kéo) ----------

type DayTabLabelProps = {
  dayId: string;
  label: string;
  hasValidCell: boolean;
};

function DayTabLabel({ dayId, label, hasValidCell }: DayTabLabelProps) {
  const { setNodeRef } = useDroppable({ id: getDayTabId(dayId) });

  return (
    <span ref={setNodeRef}>{hasValidCell ? <Badge status="success" text={label} /> : label}</span>
  );
}
