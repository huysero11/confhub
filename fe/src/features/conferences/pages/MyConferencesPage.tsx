// MyConferencesPage.tsx — trang "Hội nghị của tôi" (/manage/conferences): lưới thẻ hội nghị
// BTC đang tổ chức, nút tạo hội nghị; chưa có hội nghị nào thì hiện màn trống mời tạo.
import { Button, Card, Col, Empty, Row, Typography, theme } from "antd";
import { PlusOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";
import { PageHeader } from "@/components/PageHeader";
import { ConferenceCard } from "../components/ConferenceCard";
import { ConferenceQueryFallback } from "../components/ConferenceQueryFallback";
import { useMyConferences } from "../hooks/useMyConferences";

export function MyConferencesPage() {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const navigate = useNavigate();
  const conferencesQuery = useMyConferences();
  const conferences = conferencesQuery.data;

  const createButton = (
    <Button
      type="primary"
      icon={<PlusOutlined />}
      onClick={() => void navigate("/manage/conferences/new")}
    >
      {t("conferences.list.create")}
    </Button>
  );

  return (
    <>
      <PageHeader
        title={t("conferences.list.title")}
        extra={conferences?.length ? createButton : null}
      />

      {/* Đang tải / lỗi */}
      {!conferences && (
        <ConferenceQueryFallback
          error={conferencesQuery.error}
          onRetry={() => void conferencesQuery.refetch()}
        />
      )}

      {/* Chưa có hội nghị nào */}
      {conferences?.length === 0 && (
        <Card>
          <Empty
            description={
              <>
                <Typography.Title level={5}>{t("conferences.list.emptyTitle")}</Typography.Title>
                <Typography.Text type="secondary">
                  {t("conferences.list.emptyDescription")}
                </Typography.Text>
              </>
            }
          >
            {createButton}
          </Empty>
        </Card>
      )}

      {/* Lưới thẻ hội nghị */}
      {conferences && conferences.length > 0 && (
        <Row gutter={[token.marginMD, token.marginMD]}>
          {conferences.map((conference) => (
            <Col key={conference.id} xs={24} md={12} xl={8}>
              <ConferenceCard conference={conference} />
            </Col>
          ))}
        </Row>
      )}
    </>
  );
}
