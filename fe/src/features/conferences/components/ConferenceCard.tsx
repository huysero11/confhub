// ConferenceCard.tsx — thẻ một hội nghị ở màn "Hội nghị của tôi".
// Chứa: trạng thái, tên theo ngôn ngữ, khoảng ngày · địa điểm, 3 số (phòng, phiên, diễn giả
// nhận lời / được mời) và nút Mở (sang Tổng quan).
import { Button, Card, Flex, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";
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
