// ConferenceAbout.tsx — thẻ "Giới thiệu" của trang chi tiết: mô tả, ngày tổ chức (thứ, giờ), chế độ duyệt,
// bảng loại vé (giá, còn chỗ / hết vé · số người chờ — BR49).
import { Card, Col, Flex, Row, Table, Tag, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { formatDate, formatWeekday } from "@/features/conferences/dateText";
import { formatPrice } from "@/features/ticketTypes/priceText";
import { formatTime } from "../browseText";
import type { PublicConferenceDetail, PublicTicketType } from "../types";

type ConferenceAboutProps = {
  conference: PublicConferenceDetail;
};

export function ConferenceAbout({ conference }: ConferenceAboutProps) {
  const { t, i18n } = useTranslation();
  const isEnglish = i18n.language === "en";
  const description = isEnglish ? conference.descriptionEn : conference.descriptionVi;

  return (
    <Card title={t("browse.about")}>
      <Flex vertical gap="middle">
        {description && (
          <Typography.Paragraph style={{ margin: 0 }}>{description}</Typography.Paragraph>
        )}

        {/* Ngày tổ chức, chế độ duyệt */}
        <Row gutter={[16, 16]}>
          <Col xs={24} md={12}>
            <Typography.Text type="secondary">{t("browse.days")}</Typography.Text>
            {conference.days.map((day) => (
              <div key={day.date}>
                {formatWeekday(day.date, i18n.language)} {formatDate(day.date, i18n.language)} ·{" "}
                {formatTime(day.startTime)}–{formatTime(day.endTime)}
              </div>
            ))}
          </Col>
          <Col xs={24} md={12}>
            <Typography.Text type="secondary">{t("browse.approval")}</Typography.Text>
            <div>
              {conference.requireApproval ? t("browse.approvalManual") : t("browse.approvalAuto")}
            </div>
          </Col>
        </Row>

        {/* Loại vé */}
        {conference.ticketTypes.length > 0 && (
          <>
            <Typography.Text type="secondary">{t("browse.ticketTypes")}</Typography.Text>
            <Table<PublicTicketType>
              rowKey="id"
              size="small"
              showHeader={false}
              pagination={false}
              dataSource={conference.ticketTypes}
              columns={[
                {
                  key: "name",
                  render: (_, ticketType) => (isEnglish ? ticketType.nameEn : ticketType.nameVi),
                },
                {
                  key: "price",
                  align: "right",
                  render: (_, ticketType) => formatPrice(t, i18n.language, ticketType.price),
                },
                {
                  key: "remaining",
                  align: "right",
                  render: (_, ticketType) =>
                    ticketType.remaining > 0 ? (
                      <Tag color="success">
                        {t("browse.remaining", { count: ticketType.remaining })}
                      </Tag>
                    ) : (
                      <Tag color="error">
                        {t("browse.soldOut", { count: ticketType.waitlistCount })}
                      </Tag>
                    ),
                },
              ]}
            />
          </>
        )}
      </Flex>
    </Card>
  );
}
