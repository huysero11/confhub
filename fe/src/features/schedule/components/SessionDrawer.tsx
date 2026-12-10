// SessionDrawer.tsx — ngăn kéo một phiên: track, thời lượng, quy mô, quan tâm, diễn giả, vị trí, vi phạm.
// Bản nháp: chọn Ngày / Giờ / Phòng (lựa chọn vi phạm có dấu ✕ + mã, lấy từ cùng danh sách ô gợi ý khi kéo —
// dùng được bằng bàn phím), ghim, bỏ xếp. Bản khác: chỉ xem.
import { useState } from "react";
import {
  Alert,
  App,
  Button,
  Descriptions,
  Drawer,
  Flex,
  Select,
  Switch,
  Tag,
  Typography,
} from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { usePlacementOptions } from "../hooks/usePlacementOptions";
import {
  usePlaceSession,
  useSetSessionLock,
  useUnplaceSession,
} from "../hooks/useScheduleMutations";
import {
  formatPlacement,
  getDayLabel,
  getSessionTitle,
  getUnplacedReasonText,
  getViolationTexts,
} from "../scheduleText";
import type { PlacementCell, ScheduleItem, ScheduleVersionDetail } from "../types";

type SessionDrawerProps = {
  conferenceId: string;
  detail: ScheduleVersionDetail;
  item: ScheduleItem;
  isEditable: boolean;
  onClose: () => void;
};

export function SessionDrawer({
  conferenceId,
  detail,
  item,
  isEditable,
  onClose,
}: SessionDrawerProps) {
  const { t, i18n } = useTranslation();
  const { message } = App.useApp();
  const optionsQuery = usePlacementOptions(
    conferenceId,
    detail.id,
    isEditable ? item.sessionId : null,
  );
  const placeSession = usePlaceSession(conferenceId, detail.id);
  const unplaceSession = useUnplaceSession(conferenceId, detail.id);
  const setSessionLock = useSetSessionLock(conferenceId, detail.id);
  const language = i18n.language;

  // Vị trí đang chọn ở 3 ô chọn; mở ngăn kéo thì lấy vị trí hiện tại (chưa xếp: ngày đầu).
  const [dayId, setDayId] = useState(item.placement?.dayId ?? detail.days[0]?.id ?? "");
  const [startTime, setStartTime] = useState(item.placement?.startTime ?? "");
  const [roomId, setRoomId] = useState(item.placement?.roomId ?? detail.rooms[0]?.id ?? "");

  // ---------- Ô GỢI Ý CỦA NGÀY ĐANG CHỌN ----------

  const cells = optionsQuery.data?.cells ?? [];
  const startTimes: string[] = [];
  for (const cell of cells) {
    if (cell.dayId === dayId && !startTimes.includes(cell.startTime)) {
      startTimes.push(cell.startTime);
    }
  }
  startTimes.sort();

  function findCell(cellDayId: string, cellStartTime: string, cellRoomId: string) {
    for (const cell of cells) {
      if (
        cell.dayId === cellDayId &&
        cell.startTime === cellStartTime &&
        cell.roomId === cellRoomId
      ) {
        return cell;
      }
    }

    return null;
  }

  // Giờ có ít nhất một phòng hợp lệ thì không đánh dấu.
  function hasValidRoom(cellStartTime: string) {
    for (const cell of cells) {
      if (cell.dayId === dayId && cell.startTime === cellStartTime && cell.codes.length === 0) {
        return true;
      }
    }

    return false;
  }

  function getMarkedLabel(label: string, cell: PlacementCell | null) {
    if (!cell || cell.codes.length === 0) {
      return label;
    }

    return `${label} ✕ ${cell.codes.join(", ")}`;
  }

  const selectedCell = findCell(dayId, startTime, roomId);
  const isCurrentPlacement =
    item.placement?.dayId === dayId &&
    item.placement.startTime === startTime &&
    item.placement.roomId === roomId;

  // Đổi ngày mà giờ đang chọn không có ở ngày mới → bỏ chọn giờ.
  function changeDay(nextDayId: string) {
    setDayId(nextDayId);
    let hasStartTime = false;
    for (const cell of cells) {
      if (cell.dayId === nextDayId && cell.startTime === startTime) {
        hasStartTime = true;
      }
    }
    if (!hasStartTime) {
      setStartTime("");
    }
  }

  // ---------- LƯU ----------

  function place() {
    placeSession.mutate(
      { sessionId: item.sessionId, placement: { dayId, startTime, roomId } },
      {
        onSuccess: () => void message.success(t("schedule.drawer.placed")),
        onError: (failure) => void message.error(getErrorMessage(t, failure)),
      },
    );
  }

  function unplace() {
    unplaceSession.mutate(item.sessionId, {
      onSuccess: () => void message.success(t("schedule.drawer.unplaced")),
      onError: (failure) => void message.error(getErrorMessage(t, failure)),
    });
  }

  function changeLock(isLocked: boolean) {
    setSessionLock.mutate(
      { sessionId: item.sessionId, isLocked },
      { onError: (failure) => void message.error(getErrorMessage(t, failure)) },
    );
  }

  // ---------- CHỮ HIỂN THỊ ----------

  let trackName: string | null = null;
  for (const track of detail.tracks) {
    if (track.id === item.trackId) {
      trackName = language === "en" ? track.nameEn : track.nameVi;
    }
  }

  const speakerNames: string[] = [];
  for (const speaker of item.speakers) {
    speakerNames.push(speaker.fullName);
  }

  const violationTexts = getViolationTexts(t, detail, item.sessionId, language);

  return (
    <Drawer open title={getSessionTitle(item, language)} width={420} onClose={onClose}>
      <Flex vertical gap="middle">
        {/* Thông tin phiên */}
        <Descriptions
          size="small"
          column={1}
          items={[
            {
              key: "track",
              label: t("schedule.drawer.track"),
              children: trackName ? <Tag>{trackName}</Tag> : "—",
            },
            {
              key: "duration",
              label: t("schedule.drawer.duration"),
              children: t("schedule.minutes", { count: item.durationMinutes }),
            },
            {
              key: "size",
              label: t("schedule.drawer.size"),
              children: item.sizeIsEstimated
                ? t("schedule.drawer.sizeEstimated", { count: item.size })
                : item.size,
            },
            { key: "interest", label: t("schedule.drawer.interest"), children: item.interestCount },
            {
              key: "speakers",
              label: t("schedule.drawer.speakers"),
              children: speakerNames.length > 0 ? speakerNames.join(", ") : "—",
            },
          ]}
        />

        {/* Vị trí */}
        <Typography.Title level={5} style={{ margin: 0 }}>
          {t("schedule.drawer.placement")}
        </Typography.Title>

        {!isEditable && (
          <Typography.Text>
            {item.placement
              ? formatPlacement(item.placement, detail.days, detail.rooms, language)
              : getUnplacedReasonText(t, item)}
          </Typography.Text>
        )}

        {isEditable && (
          <Flex vertical gap="small">
            <Select
              aria-label={t("schedule.drawer.day")}
              value={dayId}
              onChange={changeDay}
              options={detail.days.map((day) => ({
                value: day.id,
                label: getDayLabel(day, language),
              }))}
            />
            <Select
              aria-label={t("schedule.drawer.startTime")}
              placeholder={t("schedule.drawer.startTime")}
              value={startTime || undefined}
              onChange={setStartTime}
              loading={optionsQuery.isLoading}
              options={startTimes.map((time) => ({
                value: time,
                label: hasValidRoom(time) ? time : `${time} ✕`,
              }))}
            />
            <Select
              aria-label={t("schedule.drawer.room")}
              value={roomId}
              onChange={setRoomId}
              options={detail.rooms.map((room) => ({
                value: room.id,
                label: getMarkedLabel(
                  `${room.name} · ${room.capacity}`,
                  findCell(dayId, startTime, room.id),
                ),
              }))}
            />

            {/* Kiểm vị trí đang chọn theo ô gợi ý */}
            {selectedCell && selectedCell.codes.length === 0 && (
              <Alert type="success" showIcon message={t("schedule.drawer.valid")} />
            )}
            {selectedCell && selectedCell.codes.length > 0 && (
              <Alert
                type="warning"
                showIcon
                message={selectedCell.codes
                  .map((code) => `${code}: ${t(`schedule.codes.${code}`)}`)
                  .join(" · ")}
                description={t("schedule.drawer.savedAnyway")}
              />
            )}

            <Flex gap="small" wrap>
              <Button
                type="primary"
                disabled={!selectedCell || isCurrentPlacement}
                loading={placeSession.isPending}
                onClick={place}
              >
                {t("schedule.drawer.place")}
              </Button>
              {item.placement && (
                <Button loading={unplaceSession.isPending} onClick={unplace}>
                  {t("schedule.drawer.unplace")}
                </Button>
              )}
            </Flex>

            {/* Ghim: chỉ phiên đã xếp (BR72) */}
            <Flex align="center" gap="small">
              <Switch
                aria-label={t("schedule.drawer.lock")}
                checked={item.isLocked}
                disabled={!item.placement}
                loading={setSessionLock.isPending}
                onChange={changeLock}
              />
              <Typography.Text>{t("schedule.drawer.lock")}</Typography.Text>
            </Flex>
          </Flex>
        )}

        {/* Vị trí ở bản gốc (phiên bị dời) */}
        {item.basePlacement && (
          <Typography.Text type="secondary">
            {t("schedule.movedFrom", {
              placement: formatPlacement(item.basePlacement, detail.days, detail.rooms, language),
            })}
          </Typography.Text>
        )}

        {/* Vi phạm của phiên */}
        {violationTexts.length > 0 && (
          <Alert
            type="error"
            showIcon
            message={t("schedule.drawer.violations")}
            description={
              <ul style={{ margin: 0, paddingInlineStart: 18 }}>
                {violationTexts.map((text) => (
                  <li key={text}>{text}</li>
                ))}
              </ul>
            }
          />
        )}
      </Flex>
    </Drawer>
  );
}
