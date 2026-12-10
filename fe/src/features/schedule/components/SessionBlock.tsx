// SessionBlock.tsx — khối phiên trên lưới: cao theo thời lượng, viền trái màu track, "quy mô / sức chứa",
// ghim, nhãn "Đã dời" (rê chuột thấy vị trí cũ), viền đỏ + "!" khi vi phạm. Bản nháp kéo được (@dnd-kit).
import type { CSSProperties } from "react";
import { Tag, Tooltip, Typography, theme } from "antd";
import { PushpinFilled } from "@ant-design/icons";
import { useDraggable } from "@dnd-kit/core";
import { useTranslation } from "react-i18next";
import { getSessionDragId, getTopPx, minutesToPx } from "../gridLayout";
import { getSessionCardStyle } from "../sessionCardStyle";
import { getSessionTitle } from "../scheduleText";
import type { ScheduleDay, ScheduleItem } from "../types";

type SessionBlockProps = {
  item: ScheduleItem;
  day: ScheduleDay;
  roomCapacity: number;
  trackColor: string;
  isViolating: boolean;
  isSelected: boolean;
  isEditable: boolean;
  // "Thứ Năm 03/12 09:00–10:00 · P101" khi phiên bị dời so với bản gốc.
  movedFrom: string | null;
  // Làn khi chồng giờ với khối khác trong phòng (getBlockLanes).
  lane: number;
  laneCount: number;
  onSelect: (sessionId: string) => void;
};

export function SessionBlock({
  item,
  day,
  roomCapacity,
  trackColor,
  isViolating,
  isSelected,
  isEditable,
  movedFrom,
  lane,
  laneCount,
  onSelect,
}: SessionBlockProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const { attributes, listeners, setNodeRef, isDragging } = useDraggable({
    id: getSessionDragId(item.sessionId),
    data: { sessionId: item.sessionId },
    disabled: !isEditable,
  });

  // Khối chỉ được vẽ khi phiên đã xếp vào ngày này.
  const placement = item.placement;
  if (!placement) {
    return null;
  }

  const title = getSessionTitle(item, i18n.language);
  const style: CSSProperties = {
    ...getSessionCardStyle(trackColor, token.colorBgContainer, token.colorBorderSecondary),
    position: "absolute",
    top: getTopPx(day, placement.startTime) + 1,
    height: minutesToPx(item.durationMinutes) - 2,
    left: `calc(${(lane * 100) / laneCount}% + 4px)`,
    width: `calc(${100 / laneCount}% - 8px)`,
    zIndex: 1,
    opacity: isDragging ? 0.35 : 1,
    cursor: isEditable ? "grab" : "pointer",
    outline: isViolating ? `2px solid ${token.colorError}` : undefined,
    boxShadow: isSelected ? `0 0 0 2px ${token.colorPrimary}` : undefined,
  };

  return (
    <div
      ref={setNodeRef}
      style={style}
      {...attributes}
      {...listeners}
      aria-label={title}
      onClick={() => onSelect(item.sessionId)}
    >
      {isViolating && (
        <Typography.Text strong style={{ float: "right", color: token.colorError }}>
          !
        </Typography.Text>
      )}
      <Typography.Text strong ellipsis style={{ display: "block", fontSize: token.fontSizeSM }}>
        {title}
      </Typography.Text>
      <Typography.Text type="secondary" style={{ fontSize: token.fontSizeSM }}>
        {placement.startTime}–{placement.endTime} · {item.size}/{roomCapacity}
        {item.isLocked && <PushpinFilled style={{ marginInlineStart: 4 }} />}
      </Typography.Text>
      {movedFrom && (
        <Tooltip title={t("schedule.movedFrom", { placement: movedFrom })}>
          <Tag
            color="processing"
            style={{ marginInlineStart: 4, fontSize: 11, lineHeight: "16px" }}
          >
            {t("schedule.moved")}
          </Tag>
        </Tooltip>
      )}
    </div>
  );
}
