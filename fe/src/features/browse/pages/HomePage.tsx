// HomePage.tsx — Trang chủ (route "/", Shell B — UC10): tìm theo tên / địa điểm, lọc Sắp diễn ra / Đang nhận
// đăng ký / Đã diễn ra, lưới thẻ hội nghị, phân trang. Bộ lọc nằm trên địa chỉ trang (useBrowseFilters).
import {
  Alert,
  Button,
  Col,
  Empty,
  Flex,
  Input,
  Pagination,
  Row,
  Segmented,
  Skeleton,
  Typography,
} from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { PublicConferenceCard } from "../components/PublicConferenceCard";
import { useBrowseFilters } from "../hooks/useBrowseFilters";
import { usePublicConferences } from "../hooks/usePublicConferences";
import type { PublicConferenceFilter } from "../types";

export function HomePage() {
  const { t } = useTranslation();
  const { filters, setSearchText, setFilter, setPage, clearFilters } = useBrowseFilters();
  const conferencesQuery = usePublicConferences(filters);
  const conferencePage = conferencesQuery.data;

  const filterOptions: { value: PublicConferenceFilter; label: string }[] = [
    { value: "upcoming", label: t("browse.filters.upcoming") },
    { value: "open", label: t("browse.filters.open") },
    { value: "past", label: t("browse.filters.past") },
  ];

  return (
    <Flex vertical gap="large">
      <Typography.Title level={2} style={{ margin: 0 }}>
        {t("browse.title")}
      </Typography.Title>

      {/* Tìm + lọc */}
      <Flex gap="middle" wrap align="center">
        <Input.Search
          // Địa chỉ đổi (ô tìm ở header, quay lại) thì ô tìm hiện đúng chữ đang lọc
          key={filters.q}
          defaultValue={filters.q}
          placeholder={t("browse.search")}
          aria-label={t("browse.search")}
          allowClear
          onSearch={setSearchText}
          style={{ maxWidth: 360 }}
        />
        <div style={{ maxWidth: "100%", overflowX: "auto" }}>
          <Segmented<PublicConferenceFilter>
            options={filterOptions}
            value={filters.filter}
            onChange={setFilter}
          />
        </div>
        {conferencePage && (
          <Typography.Text type="secondary">
            {t("browse.total", { count: conferencePage.total })}
          </Typography.Text>
        )}
      </Flex>

      {/* Lỗi tải / đang tải */}
      {!conferencePage && conferencesQuery.error && (
        <Alert type="error" showIcon message={getErrorMessage(t, conferencesQuery.error)} />
      )}
      {!conferencePage && !conferencesQuery.error && <Skeleton active />}

      {/* Không có hội nghị phù hợp */}
      {conferencePage && conferencePage.items.length === 0 && (
        <Empty description={t("browse.empty")}>
          <Button onClick={clearFilters}>{t("browse.clearFilters")}</Button>
        </Empty>
      )}

      {/* Lưới thẻ + phân trang */}
      {conferencePage && conferencePage.items.length > 0 && (
        <>
          <Row gutter={[16, 16]}>
            {conferencePage.items.map((conference) => (
              <Col key={conference.id} xs={24} md={12} xl={8}>
                <PublicConferenceCard conference={conference} />
              </Col>
            ))}
          </Row>
          <Pagination
            align="center"
            current={conferencePage.page}
            pageSize={conferencePage.pageSize}
            total={conferencePage.total}
            hideOnSinglePage
            showSizeChanger={false}
            onChange={setPage}
          />
        </>
      )}
    </Flex>
  );
}
