// ConferenceInvitationsCard.tsx — thẻ một hội nghị trên màn Lời mời trình bày: tên (+ nhãn "Đã công bố chương
// trình"), ngày, địa điểm, nút sang màn khai giờ rảnh (khi còn lời mời chưa từ chối — BR36) và các dòng lời mời.
import { Button, Card, Divider, Flex, Tag, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";
import { getConferenceName } from "@/features/conferences/conferenceName";
import { formatDateRange } from "@/features/conferences/dateText";
import type { InvitationResponse, MyConferenceInvitations, MyInvitation } from "../types";
import { InvitationItem } from "./InvitationItem";

type ConferenceInvitationsCardProps = {
  conference: MyConferenceInvitations;
  respondingSessionId: string | null;
  onRespond: (invitation: MyInvitation, response: InvitationResponse) => void;
};

export function ConferenceInvitationsCard({
  conference,
  respondingSessionId,
  onRespond,
}: ConferenceInvitationsCardProps) {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();

  return (
    <Card>
      {/* Đầu thẻ: tên, ngày · địa điểm, nút khai giờ rảnh */}
      <Flex justify="space-between" align="flex-start" wrap gap="middle">
        <Flex vertical>
          <Flex align="center" gap="small" wrap>
            <Typography.Title level={5} style={{ margin: 0 }}>
              {getConferenceName(conference, i18n.language)}
            </Typography.Title>
            {conference.isScheduled && <Tag color="success">{t("speaking.published")}</Tag>}
          </Flex>
          <Typography.Text type="secondary">
            {t("speaking.conferenceMeta", {
              dates: formatDateRange(conference.firstDate, conference.lastDate, i18n.language),
              venue: conference.venue,
            })}
          </Typography.Text>
        </Flex>
        {conference.canDeclareAvailability && (
          <Button
            size="small"
            onClick={() => void navigate(`/me/speaking/${conference.conferenceId}/availability`)}
          >
            {conference.availabilityDeclared
              ? t("speaking.editAvailability")
              : t("speaking.declareAvailability")}
          </Button>
        )}
      </Flex>

      {/* Các dòng lời mời, ngăn bằng đường kẻ */}
      {conference.sessions.map((invitation) => (
        <div key={invitation.sessionId}>
          <Divider />
          <InvitationItem
            invitation={invitation}
            isResponding={respondingSessionId === invitation.sessionId}
            onRespond={(response) => onRespond(invitation, response)}
          />
        </div>
      ))}
    </Card>
  );
}
