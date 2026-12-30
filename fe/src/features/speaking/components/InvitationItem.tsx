// InvitationItem.tsx — một dòng lời mời trong thẻ hội nghị: vạch màu track, tiêu đề, thời lượng +
// track, ngày giờ phòng (khi đã công bố — BR85), người cùng trình bày; bên phải nút / nhãn theo trạng thái
// của tôi (UC06, BR34). Đã nhận lời thì có nút Thiết bị mở EquipmentDrawer (UC23).
// Từ chối và rút lui hỏi xác nhận: đã từ chối thì không tự nhận lại được, phải chờ BTC mời lại.
import { useState } from "react";
import { Button, Flex, Popconfirm, Space, Typography, theme } from "antd";
import { ClockCircleOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { formatWeekdayShort } from "@/features/conferences/dateText";
import { getSessionTitle, getTrackName } from "@/features/sessions/sessionText";
import { getTrackColorByIndex } from "@/features/sessions/trackColors";
import { InvitationStatusTag } from "@/features/speakers/components/InvitationStatusTag";
import type { InvitationResponse, MyInvitation } from "../types";
import { EquipmentDrawer } from "./EquipmentDrawer";

type InvitationItemProps = {
  invitation: MyInvitation;
  isResponding: boolean;
  onRespond: (response: InvitationResponse) => void;
};

export function InvitationItem({ invitation, isResponding, onRespond }: InvitationItemProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const [isEquipmentOpen, setIsEquipmentOpen] = useState(false);

  // Dòng phụ: "60 phút · Công nghệ" (phiên không có track thì chỉ thời lượng)
  const metaParts = [t("speaking.minutes", { minutes: invitation.durationMinutes })];
  if (invitation.track) {
    metaParts.push(getTrackName(invitation.track, i18n.language));
  }

  // "Thứ Năm 03/12 · 09:00–10:00 · P101"
  const placement = invitation.placement;
  const placementText = placement
    ? [
        formatWeekdayShort(placement.date, i18n.language),
        `${placement.startTime.slice(0, 5)}–${placement.endTime.slice(0, 5)}`,
        placement.roomName,
      ].join(" · ")
    : null;

  const trackColor = invitation.track
    ? getTrackColorByIndex(invitation.track.colorIndex)
    : token.colorTextQuaternary;

  return (
    <Flex
      justify="space-between"
      align="center"
      wrap
      gap="middle"
      style={{
        borderInlineStart: `${token.lineWidthBold * 2}px solid ${trackColor}`,
        paddingInlineStart: token.paddingSM,
      }}
    >
      {/* Tiêu đề (kèm nhãn đã nhận lời), thời lượng + track, người cùng trình bày */}
      <Flex vertical gap="small">
        <Flex align="center" gap="small" wrap>
          <Typography.Text strong>{getSessionTitle(invitation, i18n.language)}</Typography.Text>
          {invitation.myStatus === "Accepted" && <InvitationStatusTag status="Accepted" />}
        </Flex>
        <Typography.Text type="secondary">{metaParts.join(" · ")}</Typography.Text>
        {placementText && (
          <Typography.Text>
            <ClockCircleOutlined /> {placementText}
          </Typography.Text>
        )}
        {invitation.coSpeakers.length > 0 && (
          <Space wrap size="small">
            <Typography.Text>{t("speaking.coSpeakers")}</Typography.Text>
            {invitation.coSpeakers.map((coSpeaker, index) => (
              <Space key={index} size="small">
                <Typography.Text>{coSpeaker.fullName}</Typography.Text>
                <InvitationStatusTag status={coSpeaker.invitationStatus} />
              </Space>
            ))}
          </Space>
        )}
      </Flex>

      {/* Nút / nhãn theo trạng thái của tôi */}
      {invitation.myStatus === "Pending" && (
        <Space>
          <Popconfirm
            title={t("speaking.declineConfirm")}
            description={t("speaking.reinviteNeeded")}
            okText={t("speaking.decline")}
            cancelText={t("common.cancel")}
            onConfirm={() => onRespond("Declined")}
          >
            <Button size="small" disabled={isResponding}>
              {t("speaking.decline")}
            </Button>
          </Popconfirm>
          <Button
            size="small"
            type="primary"
            disabled={isResponding}
            onClick={() => onRespond("Accepted")}
          >
            {t("speaking.accept")}
          </Button>
        </Space>
      )}

      {invitation.myStatus === "Accepted" && (
        <Space>
          <Button size="small" onClick={() => setIsEquipmentOpen(true)}>
            {t("speaking.equipment.open")}
          </Button>
          <Popconfirm
            title={t("speaking.withdrawConfirm")}
            description={t("speaking.reinviteNeeded")}
            okText={t("speaking.withdraw")}
            okButtonProps={{ danger: true }}
            cancelText={t("common.cancel")}
            onConfirm={() => onRespond("Declined")}
          >
            <Button size="small" danger disabled={isResponding}>
              {t("speaking.withdraw")}
            </Button>
          </Popconfirm>
        </Space>
      )}

      {invitation.myStatus === "Declined" && (
        <Flex vertical align="flex-end" gap="small">
          <InvitationStatusTag status="Declined" />
          <Typography.Text type="secondary">{t("speaking.declinedHint")}</Typography.Text>
        </Flex>
      )}

      {/* Ngăn kéo thiết bị của phiên */}
      {isEquipmentOpen && (
        <EquipmentDrawer invitation={invitation} onClose={() => setIsEquipmentOpen(false)} />
      )}
    </Flex>
  );
}
