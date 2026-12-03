// MyRegistrationsPage.tsx — trang Đăng ký của tôi (/me/registrations, cần đăng nhập — UC12): mỗi hội nghị đã
// đăng ký một thẻ (ngày, tên, địa điểm, loại vé, trạng thái); bấm thẻ sang Chi tiết đăng ký.
import { Alert, Button, Card, Empty, Flex, Skeleton, Typography, theme } from "antd";
import { RightOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";
import { PageHeader } from "@/components/PageHeader";
import { getConferenceName } from "@/features/conferences/conferenceName";
import { formatDateRange, formatWeekday } from "@/features/conferences/dateText";
import { parseApiDate } from "@/features/conferences/venueTime";
import { RegistrationStatusTag } from "@/features/registrations/components/RegistrationStatusTag";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useMyRegistrations } from "../hooks/useMyRegistrations";
import type { MyRegistrationListItem } from "../types";

export function MyRegistrationsPage() {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const navigate = useNavigate();
  const registrationsQuery = useMyRegistrations();
  const registrations = registrationsQuery.data;

  // Một thẻ: ô ngày (03 · TH12) · tên, ngày · địa điểm · loại vé · trạng thái
  function renderCard(registration: MyRegistrationListItem) {
    const firstDate = parseApiDate(registration.firstDate);
    const ticketName =
      i18n.language === "en" ? registration.ticketType.nameEn : registration.ticketType.nameVi;
    const name = getConferenceName(registration, i18n.language);

    return (
      <Card
        key={registration.conferenceId}
        hoverable
        size="small"
        role="link"
        aria-label={name}
        onClick={() => void navigate(`/me/registrations/${registration.conferenceId}`)}
      >
        <Flex align="center" gap="middle">
          {/* Ô ngày */}
          <Flex
            vertical
            align="center"
            title={formatWeekday(registration.firstDate, i18n.language)}
            style={{
              minWidth: 56,
              padding: token.paddingXS,
              border: `${token.lineWidth}px ${token.lineType} ${token.colorBorder}`,
              borderRadius: token.borderRadius,
            }}
          >
            <Typography.Text strong style={{ fontSize: token.fontSizeHeading4 }}>
              {firstDate.format("DD")}
            </Typography.Text>
            <Typography.Text type="secondary">
              {t("attend.monthShort", { month: firstDate.month() + 1 })}
            </Typography.Text>
          </Flex>

          {/* Tên, ngày · địa điểm · loại vé */}
          <Flex vertical style={{ flex: 1, minWidth: 0 }}>
            <Typography.Text strong ellipsis>
              {name}
            </Typography.Text>
            <Typography.Text type="secondary">
              {formatDateRange(registration.firstDate, registration.lastDate, i18n.language)} ·{" "}
              {registration.venue} · {ticketName}
            </Typography.Text>
          </Flex>

          {/* Trạng thái */}
          <RegistrationStatusTag
            status={registration.status}
            waitlistPosition={registration.waitlistPosition}
          />
          <RightOutlined style={{ color: token.colorTextTertiary }} />
        </Flex>
      </Card>
    );
  }

  return (
    <>
      <PageHeader title={t("attend.myTitle")} />

      {/* Lỗi tải / đang tải */}
      {!registrations && registrationsQuery.error && (
        <Alert type="error" showIcon message={getErrorMessage(t, registrationsQuery.error)} />
      )}
      {!registrations && !registrationsQuery.error && <Skeleton active />}

      {/* Chưa đăng ký hội nghị nào */}
      {registrations && registrations.length === 0 && (
        <Empty description={t("attend.myEmpty")}>
          <Button type="primary" onClick={() => void navigate("/")}>
            {t("attend.findConference")}
          </Button>
        </Empty>
      )}

      {/* Danh sách */}
      {registrations && registrations.length > 0 && (
        <Flex vertical gap="small">
          {registrations.map(renderCard)}
        </Flex>
      )}
    </>
  );
}
