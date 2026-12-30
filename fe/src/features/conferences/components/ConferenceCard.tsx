// ConferenceCard.tsx — thẻ một hội nghị ở màn "Hội nghị của tôi".
// Chứa: trạng thái, tên theo ngôn ngữ, khoảng ngày · địa điểm, dòng "Cần xử lý" (nếu có việc chờ duyệt),
// 3 số (phòng, phiên, diễn giả nhận lời / được mời) và nút Mở (sang Tổng quan).
import { Alert, Button, Card, Flex, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { Link, useNavigate } from "react-router";
import { getConferenceName } from "../conferenceName";
import { formatDateRange } from "../dateText";
import type { ConferenceListItem } from "../types";
import { ConferenceStatusTag } from "./ConferenceStatusTag";

type ConferenceCardProps = {
  conference: ConferenceListItem;
};

export function ConferenceCard({ conference }: ConferenceCardProps) {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const name = getConferenceName(conference, i18n.language);
  const dateRange = formatDateRange(conference.firstDate, conference.lastDate, i18n.language);

  return (
    <Card style={{ height: "100%" }}>
      <Flex vertical gap="small">
        {/* Trạng thái, tên, ngày và địa điểm */}
        <div>
          <ConferenceStatusTag status={conference.status} />
        </div>
        <Typography.Title level={5} style={{ margin: 0 }}>
          {name}
        </Typography.Title>
        <Typography.Text type="secondary">
          {dateRange} · {conference.venue}
        </Typography.Text>

        {/* Việc chờ ban tổ chức xử lý */}
        <PendingWork conference={conference} />

        {/* Số liệu và nút mở */}
        <Flex justify="space-between" align="flex-end" gap="middle" wrap>
          <Flex gap="large" wrap>
            <CardCount value={conference.roomCount} label={t("conferences.list.rooms")} />
            <CardCount value={conference.sessionCount} label={t("conferences.list.sessions")} />
            <CardCount
              value={`${conference.acceptedSpeakerCount}/${conference.invitedSpeakerCount}`}
              label={t("conferences.list.acceptedSpeakers")}
            />
          </Flex>
          <Button
            aria-label={t("conferences.list.openNamed", { name })}
            onClick={() => void navigate(`/manage/conferences/${conference.id}`)}
          >
            {t("conferences.list.open")}
          </Button>
        </Flex>
      </Flex>
    </Card>
  );
}

// ---------- VIỆC CẦN XỬ LÝ ----------

// Helper của ConferenceCard (cùng file): số đăng ký, yêu cầu thiết bị chờ duyệt; bấm vào là sang đúng trang.
function PendingWork({ conference }: ConferenceCardProps) {
  const { t } = useTranslation();
  const conferencePath = `/manage/conferences/${conference.id}`;
  const hasPendingWork =
    conference.pendingRegistrationCount > 0 || conference.pendingEquipmentRequestCount > 0;

  // Hội nghị đã kết thúc chỉ còn xem, không duyệt được nữa (BR82)
  if (!hasPendingWork || conference.status === "Finished") {
    return null;
  }

  return (
    <Alert
      type="warning"
      showIcon
      message={
        <Flex gap="small" wrap>
          <Typography.Text strong>{t("conferences.list.pendingWork")}</Typography.Text>
          {conference.pendingRegistrationCount > 0 && (
            <Link to={`${conferencePath}/registrations`}>
              {t("conferences.list.pendingRegistrations", {
                count: conference.pendingRegistrationCount,
              })}
            </Link>
          )}
          {conference.pendingEquipmentRequestCount > 0 && (
            <Link to={`${conferencePath}/services?tab=requests`}>
              {t("conferences.list.pendingEquipmentRequests", {
                count: conference.pendingEquipmentRequestCount,
              })}
            </Link>
          )}
        </Flex>
      }
    />
  );
}

// ---------- SỐ LIỆU TRÊN THẺ ----------

type CardCountProps = {
  value: number | string;
  label: string;
};

// Helper của ConferenceCard (cùng file): số to + nhãn nhỏ bên dưới.
function CardCount({ value, label }: CardCountProps) {
  return (
    <Flex vertical>
      <Typography.Text strong>{value}</Typography.Text>
      <Typography.Text type="secondary">{label}</Typography.Text>
    </Flex>
  );
}
