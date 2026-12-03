// ConferenceHeader.tsx — đầu trang chi tiết hội nghị: hạn / trạng thái đăng ký, tên, ngày · địa điểm và
// thao tác theo người xem: "Đăng ký tham dự" / nhãn đăng ký của tôi + link / câu báo không nhận đăng ký.
import { Button, Card, Flex, Tag, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { Link, useNavigate } from "react-router";
import { ConferenceStatusTag } from "@/features/conferences/components/ConferenceStatusTag";
import { getConferenceName } from "@/features/conferences/conferenceName";
import { formatDate, formatWeekday } from "@/features/conferences/dateText";
import { RegistrationStatusTag } from "@/features/registrations/components/RegistrationStatusTag";
import { formatDeadline } from "../browseText";
import type { PublicConferenceDetail } from "../types";

type ConferenceHeaderProps = {
  conference: PublicConferenceDetail;
};

export function ConferenceHeader({ conference }: ConferenceHeaderProps) {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const isOpen = conference.status === "RegistrationOpen";

  // "Thứ Năm 03/12/2026 – Thứ Sáu 04/12/2026"; một ngày thì chỉ một vế
  const dayTexts: string[] = [];
  const firstDay = conference.days[0];
  const lastDay = conference.days[conference.days.length - 1];
  if (firstDay) {
    dayTexts.push(
      `${formatWeekday(firstDay.date, i18n.language)} ${formatDate(firstDay.date, i18n.language)}`,
    );
  }
  if (lastDay && lastDay !== firstDay) {
    dayTexts.push(
      `${formatWeekday(lastDay.date, i18n.language)} ${formatDate(lastDay.date, i18n.language)}`,
    );
  }

  return (
    <Card>
      <Flex justify="space-between" align="flex-start" gap="middle" wrap>
        {/* Hạn đăng ký, tên, ngày · địa điểm */}
        <Flex vertical gap="small" style={{ minWidth: 0 }}>
          <div>
            {isOpen ? (
              <Tag color="success">
                {t("browse.openUntil", {
                  deadline: formatDeadline(conference.registrationCloseAt),
                })}
              </Tag>
            ) : (
              <ConferenceStatusTag status={conference.status} />
            )}
          </div>
          <Typography.Title level={2} style={{ margin: 0 }}>
            {getConferenceName(conference, i18n.language)}
          </Typography.Title>
          <Typography.Text type="secondary">
            {dayTexts.join(" – ")} · {conference.venue}
          </Typography.Text>
        </Flex>

        {/* Thao tác theo người xem */}
        {conference.myRegistration && (
          <Flex vertical align="flex-end" gap="small">
            <RegistrationStatusTag
              status={conference.myRegistration.status}
              waitlistPosition={conference.myRegistration.waitlistPosition}
            />
            <Link to={`/me/registrations/${conference.id}`}>{t("browse.viewMyRegistration")}</Link>
          </Flex>
        )}
        {!conference.myRegistration && isOpen && (
          <Button
            type="primary"
            size="large"
            onClick={() => void navigate(`/conferences/${conference.id}/register`)}
          >
            {t("browse.register")}
          </Button>
        )}
        {!conference.myRegistration && !isOpen && (
          <Typography.Text type="secondary">{t("browse.notAccepting")}</Typography.Text>
        )}
      </Flex>
    </Card>
  );
}
