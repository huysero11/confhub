// PublicConferenceCard.tsx — thẻ một hội nghị ở Trang chủ: nhãn hạn / trạng thái đăng ký, tên, ngày · địa
// điểm, số phiên, giá thấp nhất ("Từ 100.000 ₫" / "Miễn phí"). Bấm thẻ sang trang chi tiết.
import { Card, Flex, Tag, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";
import { ConferenceStatusTag } from "@/features/conferences/components/ConferenceStatusTag";
import { getConferenceName } from "@/features/conferences/conferenceName";
import { formatDateRange } from "@/features/conferences/dateText";
import { formatPrice } from "@/features/ticketTypes/priceText";
import { formatDeadlineShort } from "../browseText";
import type { PublicConferenceListItem } from "../types";

type PublicConferenceCardProps = {
  conference: PublicConferenceListItem;
};

export function PublicConferenceCard({ conference }: PublicConferenceCardProps) {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const name = getConferenceName(conference, i18n.language);

  // Giá: chưa có loại vé thì không ghi; giá thấp nhất 0 → "Miễn phí"
  let priceText: string | null = null;
  if (conference.minPrice !== null) {
    priceText =
      conference.minPrice === 0
        ? t("ticketTypes.free")
        : t("browse.fromPrice", { price: formatPrice(t, i18n.language, conference.minPrice) });
  }

  return (
    <Card
      hoverable
      role="link"
      aria-label={name}
      style={{ height: "100%" }}
      onClick={() => void navigate(`/conferences/${conference.id}`)}
    >
      <Flex vertical gap="small">
        {/* Đang nhận đăng ký → ghi hạn; trạng thái khác → nhãn trạng thái */}
        <div>
          {conference.status === "RegistrationOpen" ? (
            <Tag color="success">
              {t("browse.openUntil", {
                deadline: formatDeadlineShort(conference.registrationCloseAt),
              })}
            </Tag>
          ) : (
            <ConferenceStatusTag status={conference.status} />
          )}
        </div>

        <Typography.Title level={5} style={{ margin: 0 }}>
          {name}
        </Typography.Title>
        <Typography.Text type="secondary">
          {formatDateRange(conference.firstDate, conference.lastDate, i18n.language)} ·{" "}
          {conference.venue}
        </Typography.Text>

        {/* Số phiên · giá */}
        <Flex justify="space-between" gap="small" wrap>
          <Typography.Text type="secondary">
            {t("browse.sessionCount", { count: conference.sessionCount })}
          </Typography.Text>
          {priceText && <Typography.Text strong>{priceText}</Typography.Text>}
        </Flex>
      </Flex>
    </Card>
  );
}
