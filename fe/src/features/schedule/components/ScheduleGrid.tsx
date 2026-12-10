// ScheduleGrid.tsx — lưới một ngày: giờ theo hàng (15 phút / hàng, nhãn mỗi 30 phút) × phòng theo cột,
// khung nghỉ là dải xám ngang qua mọi phòng. Đang kéo thì tô các ô gợi ý (xanh đặt được / đỏ vi phạm — BR71);
// mỗi ô là một vùng thả của @dnd-kit.
import { Typography, theme } from "antd";
import { useDroppable } from "@dnd-kit/core";
import { useTranslation } from "react-i18next";
import { toMinutes } from "@/features/conferences/venueTime";
import {
  getBlockLanes,
  getCellId,
  getDayHeightPx,
  getHalfHourMarks,
  getTopPx,
  minutesToPx,
  ROW_HEIGHT,
  TIME_COLUMN_WIDTH,
  toTimeText,
} from "../gridLayout";
import type { PlacementCell, ScheduleDay, ScheduleItem, ScheduleRoom } from "../types";
import { SessionBlock } from "./SessionBlock";

type ScheduleGridProps = {
  day: ScheduleDay;
  rooms: ScheduleRoom[];
  items: ScheduleItem[];
  trackColors: Map<string, string>;
  violatingSessionIds: Set<string>;
  movedFromTexts: Map<string, string>;
  selectedSessionId: string | null;
  isEditable: boolean;
  // Ô gợi ý của ngày này khi đang kéo; null khi không kéo.
  dragCells: PlacementCell[] | null;
  onSelectSession: (sessionId: string) => void;
};

export function ScheduleGrid({
  day,
  rooms,
  items,
  trackColors,
  violatingSessionIds,
  movedFromTexts,
  selectedSessionId,
  isEditable,
  dragCells,
  onSelectSession,
}: ScheduleGridProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const height = getDayHeightPx(day);
  const halfHourMarks = getHalfHourMarks(day);
  const noTrackColor = token.colorTextQuaternary;

  return (
    <div style={{ overflowX: "auto" }}>
      <div
        style={{
          display: "grid",
          gridTemplateColumns: `${TIME_COLUMN_WIDTH}px repeat(${rooms.length}, minmax(150px, 1fr))`,
        }}
      >
        {/* Đầu cột: tên phòng · sức chứa */}
        <div
          style={{ position: "sticky", left: 0, zIndex: 3, background: token.colorBgContainer }}
        />
        {rooms.map((room) => (
          <div
            key={room.id}
            style={{
              padding: `${token.paddingXS}px ${token.paddingSM}px`,
              borderBottom: `1px solid ${token.colorBorderSecondary}`,
            }}
          >
            <Typography.Text strong>{room.name}</Typography.Text>
            <Typography.Text type="secondary">
              {" "}
              · {room.capacity} {t("schedule.seats")}
            </Typography.Text>
          </div>
        ))}

        {/* Cột giờ: dính bên trái khi cuộn ngang */}
        <div
          style={{
            position: "sticky",
            left: 0,
            zIndex: 3,
            height,
            background: token.colorBgContainer,
          }}
        >
          {halfHourMarks.map((minute) => (
            <Typography.Text
              key={minute}
              type="secondary"
              style={{
                position: "absolute",
                top: minutesToPx(minute - toMinutes(day.startTime)) - 8,
                right: token.paddingXS,
                fontSize: token.fontSizeSM,
              }}
            >
              {toTimeText(minute)}
            </Typography.Text>
          ))}
        </div>

        {/* Mỗi phòng một cột */}
        {rooms.map((room, roomIndex) => {
          // Khối của phòng này trong ngày; khối chồng giờ chia làn
          const roomItems: ScheduleItem[] = [];
          const blocks = [];
          for (const item of items) {
            if (item.placement?.dayId === day.id && item.placement.roomId === room.id) {
              roomItems.push(item);
              const start = toMinutes(item.placement.startTime);
              blocks.push({ id: item.sessionId, start, end: start + item.durationMinutes });
            }
          }
          const lanes = getBlockLanes(blocks);

          return (
            <div
              key={room.id}
              style={{
                position: "relative",
                height,
                borderLeft: `1px solid ${token.colorBorderSecondary}`,
              }}
            >
              {/* Đường kẻ mỗi 30 phút (đậm ở giờ chẵn) */}
              {halfHourMarks.map((minute) => (
                <div
                  key={minute}
                  style={{
                    position: "absolute",
                    left: 0,
                    right: 0,
                    top: minutesToPx(minute - toMinutes(day.startTime)),
                    borderTop: `1px ${minute % 60 === 0 ? "solid" : "dashed"} ${token.colorBorderSecondary}`,
                  }}
                />
              ))}

              {/* Khung nghỉ: tên ghi ở cột đầu */}
              {day.breaks.map((breakSlot) => (
                <div
                  key={breakSlot.id}
                  title={`${breakSlot.name} ${breakSlot.startTime}–${breakSlot.endTime}`}
                  style={{
                    position: "absolute",
                    left: 0,
                    right: 0,
                    top: getTopPx(day, breakSlot.startTime),
                    height: getTopPx(day, breakSlot.endTime) - getTopPx(day, breakSlot.startTime),
                    background: token.colorFillSecondary,
                    overflow: "hidden",
                    paddingInlineStart: token.paddingXS,
                  }}
                >
                  {roomIndex === 0 && (
                    <Typography.Text type="secondary" style={{ fontSize: token.fontSizeSM }}>
                      {breakSlot.name} {breakSlot.startTime}–{breakSlot.endTime}
                    </Typography.Text>
                  )}
                </div>
              ))}

              {/* Khối phiên */}
              {roomItems.map((item) => {
                const lane = lanes.get(item.sessionId) ?? { lane: 0, laneCount: 1 };

                return (
                  <SessionBlock
                    key={item.sessionId}
                    item={item}
                    day={day}
                    roomCapacity={room.capacity}
                    trackColor={
                      item.trackId ? (trackColors.get(item.trackId) ?? noTrackColor) : noTrackColor
                    }
                    isViolating={violatingSessionIds.has(item.sessionId)}
                    isSelected={selectedSessionId === item.sessionId}
                    isEditable={isEditable}
                    movedFrom={movedFromTexts.get(item.sessionId) ?? null}
                    lane={lane.lane}
                    laneCount={lane.laneCount}
                    onSelect={onSelectSession}
                  />
                );
              })}

              {/* Ô gợi ý khi kéo */}
              {dragCells?.map((cell) =>
                cell.roomId === room.id ? (
                  <DropCell key={getCellId(cell)} day={day} cell={cell} />
                ) : null,
              )}
            </div>
          );
        })}
      </div>
    </div>
  );
}

// ---------- MỘT Ô GỢI Ý (VÙNG THẢ) ----------

type DropCellProps = {
  day: ScheduleDay;
  cell: PlacementCell;
};

function DropCell({ day, cell }: DropCellProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const { setNodeRef, isOver } = useDroppable({ id: getCellId(cell) });
  const isValid = cell.codes.length === 0;

  const reasons: string[] = [];
  for (const code of cell.codes) {
    reasons.push(`${code}: ${t(`schedule.codes.${code}`)}`);
  }

  return (
    <div
      ref={setNodeRef}
      title={isValid ? cell.startTime : `${cell.startTime} · ${reasons.join(", ")}`}
      style={{
        position: "absolute",
        left: 2,
        right: 2,
        top: getTopPx(day, cell.startTime) + 1,
        height: ROW_HEIGHT - 2,
        // Dưới khối phiên (zIndex 1): vẫn thấy phiên đang chiếm chỗ; @dnd-kit dò vùng thả theo toạ độ.
        zIndex: 0,
        borderRadius: 3,
        background: isValid ? token.colorSuccessBg : token.colorErrorBg,
        outline: isOver
          ? `2px solid ${isValid ? token.colorSuccess : token.colorError}`
          : undefined,
      }}
    />
  );
}
