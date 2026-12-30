// ServicesPage.tsx — trang Dịch vụ (/manage/conferences/:conferenceId/services, cần Service.Manage), 3 tab trên địa
// chỉ (?tab=breaks): Danh mục · Suất trong khung nghỉ · Yêu cầu thiết bị. Nút ở đầu trang đổi theo tab.
import { useState } from "react";
import { Alert, Badge, Button, Flex, Space, Tabs, Tooltip } from "antd";
import { PlusOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { useSearchParams } from "react-router";
import { PageHeader } from "@/components/PageHeader";
import { ConferenceQueryFallback } from "@/features/conferences/components/ConferenceQueryFallback";
import { useConference } from "@/features/conferences/hooks/useConference";
import { useConferenceIdParam } from "@/features/conferences/hooks/useConferenceIdParam";
import { AddEquipmentModal } from "../components/AddEquipmentModal";
import { BreakServicesTab } from "../components/BreakServicesTab";
import { CatalogTab } from "../components/CatalogTab";
import { EquipmentRequestsTab } from "../components/EquipmentRequestsTab";
import { ServiceItemModal } from "../components/ServiceItemModal";
import {
  useEquipmentRequests,
  usePendingEquipmentCount,
  useServiceItems,
} from "../hooks/useServices";
import { MAX_SERVICE_ITEMS } from "../serviceLimits";
import type { ServiceItem } from "../types";

type ServicesTab = "catalog" | "breaks" | "requests";

const servicesTabs: ServicesTab[] = ["catalog", "breaks", "requests"];

// Hộp đang mở: thêm mặt hàng (serviceItem rỗng) hoặc sửa một mặt hàng.
type ServiceItemModalState = { serviceItem?: ServiceItem };

export function ServicesPage() {
  const { t } = useTranslation();
  const conferenceId = useConferenceIdParam();
  const [searchParams, setSearchParams] = useSearchParams();
  const conferenceQuery = useConference(conferenceId);
  const itemsQuery = useServiceItems(conferenceId);
  const requestsQuery = useEquipmentRequests(conferenceId);
  const pendingCount = usePendingEquipmentCount(conferenceId);
  const [itemModal, setItemModal] = useState<ServiceItemModalState | null>(null);
  const [isAddEquipmentOpen, setIsAddEquipmentOpen] = useState(false);
  const conference = conferenceQuery.data;
  const serviceItems = itemsQuery.data;
  const requests = requestsQuery.data;

  if (!conference || !serviceItems || !requests) {
    return (
      <ConferenceQueryFallback
        error={conferenceQuery.error ?? itemsQuery.error ?? requestsQuery.error}
        onRetry={() => {
          void conferenceQuery.refetch();
          void itemsQuery.refetch();
          void requestsQuery.refetch();
        }}
      />
    );
  }

  const tabParam = searchParams.get("tab");
  const activeTab = servicesTabs.find((tab) => tab === tabParam) ?? "catalog";
  const isReadOnly = conference.status === "Finished";

  // ---------- NÚT ĐẦU TRANG ----------

  function renderHeaderButton() {
    if (isReadOnly || activeTab === "breaks") {
      return null;
    }

    if (activeTab === "requests") {
      return (
        <Button icon={<PlusOutlined />} onClick={() => setIsAddEquipmentOpen(true)}>
          {t("services.requests.add")}
        </Button>
      );
    }

    const isFull = serviceItems !== undefined && serviceItems.length >= MAX_SERVICE_ITEMS;

    return (
      <Tooltip title={isFull ? t("errors.TooManyServiceItems") : undefined}>
        <span>
          <Button
            type="primary"
            icon={<PlusOutlined />}
            disabled={isFull}
            onClick={() => setItemModal({})}
          >
            {t("services.catalog.add")}
          </Button>
        </span>
      </Tooltip>
    );
  }

  return (
    <>
      <PageHeader title={t("services.title")} extra={renderHeaderButton()} />

      <Flex vertical gap="middle">
        {/* Hội nghị đã kết thúc: chỉ xem (BR82) */}
        {isReadOnly && <Alert type="info" showIcon message={t("errors.ConferenceFinished")} />}

        <Tabs
          activeKey={activeTab}
          onChange={(tab) => setSearchParams(tab === "catalog" ? {} : { tab })}
          items={[
            {
              key: "catalog",
              label: t("services.tabs.catalog"),
              children: (
                <CatalogTab
                  conferenceId={conferenceId}
                  serviceItems={serviceItems}
                  isReadOnly={isReadOnly}
                  onEdit={(serviceItem) => setItemModal({ serviceItem })}
                />
              ),
            },
            {
              key: "breaks",
              label: t("services.tabs.breaks"),
              children: (
                <BreakServicesTab
                  conference={conference}
                  serviceItems={serviceItems}
                  isReadOnly={isReadOnly}
                />
              ),
            },
            {
              key: "requests",
              label: (
                <Space size="small">
                  {t("services.tabs.requests")}
                  <Badge count={pendingCount} />
                </Space>
              ),
              children: (
                <EquipmentRequestsTab
                  conferenceId={conferenceId}
                  requests={requests}
                  isReadOnly={isReadOnly}
                />
              ),
            },
          ]}
        />
      </Flex>

      {/* Hộp thêm / sửa mặt hàng, hộp thêm thiết bị cho phiên */}
      {itemModal && (
        <ServiceItemModal
          conferenceId={conferenceId}
          serviceItem={itemModal.serviceItem}
          onClose={() => setItemModal(null)}
        />
      )}
      {isAddEquipmentOpen && (
        <AddEquipmentModal
          conferenceId={conferenceId}
          serviceItems={serviceItems}
          onClose={() => setIsAddEquipmentOpen(false)}
        />
      )}
    </>
  );
}
