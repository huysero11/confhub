// UnplacedPanel.tsx — cột "Chưa xếp (n)" bên phải lưới: phiên chưa có vị trí kèm lý do (BR67), kéo được vào
// lưới (bản nháp). Cả cột là vùng thả: kéo một phiên trên lưới vào đây = bỏ xếp (BR72).
import { Card, Flex, Typography, theme } from "antd";
import { useDraggable, useDroppable } from "@dnd-kit/core";
import { useTranslation } from "react-i18next";
import { getSessionDragId, UNPLACED_ZONE_ID } from "../gridLayout";
import { getSessionCardStyle } from "../sessionCardStyle";
import { getSessionTitle, getUnplacedReasonText } from "../scheduleText";
import type { ScheduleItem } from "../types";

type UnplacedPanelProps = {
  items: ScheduleItem[];
  trackColors: Map<string, string>;
  isEditable: boolean;
  // Đang kéo một phiên đã xếp → hiện ô "Thả vào đây để bỏ xếp".
  isDraggingPlaced: boolean;
  onSelectSession: (sessionId: string) => void;
};

export function UnplacedPanel({
  items,
  trackColors,
  isEditable,
  isDraggingPlaced,
  onSelectSession,
}: UnplacedPanelProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const { setNodeRef, isOver } = useDroppable({ id: UNPLACED_ZONE_ID, disabled: !isEditable });

  return (
    <Card
      ref={setNodeRef}
      size="small"
      title={t("schedule.unplacedTitle", { count: items.length })}
      style={{ outline: isOver ? `2px solid ${token.colorPrimary}` : undefined }}
    >
      <Flex vertical gap="small">
        {items.length === 0 && (
          <Typography.Text type="secondary">{t("schedule.noUnplaced")}</Typography.Text>
        )}

        {/* Thẻ phiên chưa xếp */}
        {items.map((item) => (
          <UnplacedCard
            key={item.sessionId}
            item={item}
            trackColor={
              item.trackId
                ? (trackColors.get(item.trackId) ?? token.colorTextQuaternary)
                : token.colorTextQuaternary
            }
            isEditable={isEditable}
            onSelect={onSelectSession}
          />
        ))}

        {/* Vùng thả để bỏ xếp */}
        {isDraggingPlaced && (
          <div
            style={{
              padding: token.paddingSM,
              border: `1px dashed ${token.colorBorder}`,
              borderRadius: token.borderRadius,
              textAlign: "center",
            }}
          >
            <Typography.Text type="secondary">{t("schedule.dropToUnplace")}</Typography.Text>
          </div>
        )}
      </Flex>
    </Card>
  );
}

// ---------- MỘT THẺ PHIÊN CHƯA XẾP ----------

type UnplacedCardProps = {
  item: ScheduleItem;
  trackColor: string;
  isEditable: boolean;
  onSelect: (sessionId: string) => void;
};

function UnplacedCard({ item, trackColor, isEditable, onSelect }: UnplacedCardProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const { attributes, listeners, setNodeRef, isDragging } = useDraggable({
    id: getSessionDragId(item.sessionId),
    data: { sessionId: item.sessionId },
    disabled: !isEditable,
  });

  const speakerNames: string[] = [];
  for (const speaker of item.speakers) {
    speakerNames.push(speaker.fullName);
  }

  return (
    <div
      ref={setNodeRef}
      {...attributes}
      {...listeners}
      onClick={() => onSelect(item.sessionId)}
      style={{
        ...getSessionCardStyle(trackColor, token.colorBgContainer, token.colorBorderSecondary),
        padding: token.paddingXS,
        opacity: isDragging ? 0.35 : 1,
        cursor: isEditable ? "grab" : "pointer",
      }}
    >
      <Typography.Text strong style={{ display: "block" }}>
        {getSessionTitle(item, i18n.language)}
      </Typography.Text>
      <Typography.Text type="secondary" style={{ display: "block", fontSize: token.fontSizeSM }}>
        {t("schedule.minutes", { count: item.durationMinutes })}
        {speakerNames.length > 0 && ` · ${speakerNames.join(", ")}`}
      </Typography.Text>
      <Typography.Text style={{ fontSize: token.fontSizeSM, color: token.colorWarningText }}>
        {getUnplacedReasonText(t, item)}
      </Typography.Text>
    </div>
  );
}
