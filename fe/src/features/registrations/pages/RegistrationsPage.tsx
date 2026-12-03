// RegistrationsPage.tsx — trang Đăng ký (/manage/conferences/:conferenceId/registrations,
// cần Registration.Manage): số liệu, tab trạng thái, lọc loại vé, tìm, bảng chọn nhiều dòng → Duyệt / Từ chối.
// Bộ lọc nằm trên địa chỉ trang (useRegistrationFilters); đổi bộ lọc / trang thì bỏ chọn.
import { useState } from "react";
import { App, Button, Card, Flex, Input, Segmented, Select, Typography, theme } from "antd";
import { useTranslation } from "react-i18next";
import { PageHeader } from "@/components/PageHeader";
import { hasPermission, Permissions } from "@/features/auth/permissions";
import { useAuthSession } from "@/features/auth/hooks/useAuthSession";
import { ConferenceQueryFallback } from "@/features/conferences/components/ConferenceQueryFallback";
import { useConferenceIdParam } from "@/features/conferences/hooks/useConferenceIdParam";
import { useTicketTypes } from "@/features/ticketTypes/hooks/useTicketTypes";
import { getErrorMessage } from "@/i18n/errorMessage";
import { RegistrationStats } from "../components/RegistrationStats";
import { RegistrationTable } from "../components/RegistrationTable";
import { useRegistrationFilters } from "../hooks/useRegistrationFilters";
import { useRegistrations } from "../hooks/useRegistrations";
import { useApproveRegistrations, useRejectRegistrations } from "../hooks/useReviewMutations";
import type {
  RegistrationBatchResponse,
  RegistrationCounts,
  RegistrationListItem,
  RegistrationTab,
} from "../types";

// Các dòng đang chọn gắn với bộ lọc lúc chọn: bộ lọc / trang đổi thì coi như chưa chọn gì.
type Selection = {
  filtersKey: string;
  rows: RegistrationListItem[];
};

const tabs: RegistrationTab[] = ["Pending", "Approved", "Waitlisted", "Rejected", "All"];

// Số trên tab; "Tất cả" không ghi số.
function getTabCount(counts: RegistrationCounts, tab: RegistrationTab) {
  switch (tab) {
    case "Pending":
      return counts.pending;
    case "Approved":
      return counts.approved;
    case "Waitlisted":
      return counts.waitlisted;
    case "Rejected":
      return counts.rejected;
    default:
      return null;
  }
}

export function RegistrationsPage() {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const { message, modal } = App.useApp();
  const conferenceId = useConferenceIdParam();
  const session = useAuthSession();
  const { filters, setStatus, setTicketTypeId, setSearchText, setPage } = useRegistrationFilters();
  const registrationsQuery = useRegistrations(conferenceId, filters);
  const ticketTypesQuery = useTicketTypes(
    conferenceId,
    hasPermission(session?.user, Permissions.TicketManage),
  );
  const approveRegistrations = useApproveRegistrations(conferenceId);
  const rejectRegistrations = useRejectRegistrations(conferenceId);
  const [selection, setSelection] = useState<Selection>({ filtersKey: "", rows: [] });
  const registrationPage = registrationsQuery.data;

  if (!registrationPage) {
    return (
      <ConferenceQueryFallback
        error={registrationsQuery.error}
        onRetry={() => void registrationsQuery.refetch()}
      />
    );
  }

  // ---------- CHỌN DÒNG ----------

  const filtersKey = JSON.stringify(filters);
  const selectedRows = selection.filtersKey === filtersKey ? selection.rows : [];
  const selectedIds: string[] = [];
  let selectedPendingCount = 0;
  for (const row of selectedRows) {
    selectedIds.push(row.id);
    if (row.status === "Pending") {
      selectedPendingCount++;
    }
  }

  function clearSelection() {
    setSelection({ filtersKey: "", rows: [] });
  }

  // ---------- DUYỆT / TỪ CHỐI ----------

  // "Đã duyệt 18 đăng ký. (Bỏ qua 2 …) 1 người trong danh sách chờ đã được xếp chỗ."
  function showResult(doneText: string, result: RegistrationBatchResponse) {
    let text = doneText;
    if (result.skippedCount > 0) {
      text += ` ${t("registrations.skipped", { count: result.skippedCount })}`;
    }
    if (result.promotedCount > 0) {
      text += ` ${t("registrations.promoted", { count: result.promotedCount })}`;
    }

    void message.success(text);
  }

  function approve() {
    approveRegistrations.mutate(selectedIds, {
      onSuccess: (result) => {
        showResult(t("registrations.approved", { count: result.changedCount }), result);
        clearSelection();
      },
      onError: (failure) => void message.error(getErrorMessage(t, failure)),
    });
  }

  // Từ chối không hoàn tác được (người bị từ chối không đăng ký lại) → hỏi xác nhận trước.
  function confirmReject() {
    void modal.confirm({
      title: t("registrations.rejectTitle", { count: selectedIds.length }),
      content:
        selectedPendingCount > 0
          ? `${t("registrations.rejectBody")} ${t("registrations.rejectReleases", { count: selectedPendingCount })}`
          : t("registrations.rejectBody"),
      okText: t("registrations.reject"),
      okButtonProps: { danger: true },
      cancelText: t("common.cancel"),
      onOk: async () => {
        try {
          const result = await rejectRegistrations.mutateAsync(selectedIds);
          showResult(t("registrations.rejected", { count: result.changedCount }), result);
          clearSelection();
        } catch (failure) {
          void message.error(getErrorMessage(t, failure));
        }
      },
    });
  }

  // ---------- TÊN LOẠI VÉ ----------

  const ticketTypes = ticketTypesQuery.data ?? [];
  const ticketTypeNames = new Map<string, string>();
  const ticketTypeOptions = [{ value: "", label: t("registrations.allTicketTypes") }];
  for (const ticketType of ticketTypes) {
    const name = i18n.language === "en" ? ticketType.nameEn : ticketType.nameVi;
    ticketTypeNames.set(ticketType.id, name);
    ticketTypeOptions.push({ value: ticketType.id, label: name });
  }

  // ---------- TAB ----------

  const tabOptions = [];
  for (const tab of tabs) {
    const count = getTabCount(registrationPage.counts, tab);
    const label = t(`registrations.tabs.${tab}`);
    tabOptions.push({ value: tab, label: count === null ? label : `${label} (${count})` });
  }

  const isWaitlistTab = filters.status === "Waitlisted";
  const emptyText = filters.q
    ? t("registrations.noMatch")
    : t(`registrations.empty.${filters.status}`);

  return (
    <>
      <PageHeader title={t("registrations.title")} />

      {/* Số liệu */}
      <RegistrationStats counts={registrationPage.counts} meals={registrationPage.meals} />

      <Card>
        <Flex vertical gap="middle">
          {/* Tab trạng thái + lọc loại vé + tìm */}
          <Flex justify="space-between" gap="middle" wrap>
            <div style={{ maxWidth: "100%", overflowX: "auto" }}>
              <Segmented<RegistrationTab>
                options={tabOptions}
                value={filters.status}
                onChange={setStatus}
              />
            </div>
            <Flex gap="small" wrap>
              <Select
                aria-label={t("registrations.columns.ticketType")}
                value={filters.ticketTypeId ?? ""}
                options={ticketTypeOptions}
                onChange={(value: string) => setTicketTypeId(value || null)}
                style={{ minWidth: 180 }}
              />
              <Input.Search
                // Địa chỉ đổi (quay lại, đổi tab) thì ô tìm hiện đúng chữ đang lọc
                key={filters.q}
                defaultValue={filters.q}
                placeholder={t("registrations.search")}
                aria-label={t("registrations.search")}
                allowClear
                onSearch={setSearchText}
                style={{ width: 240 }}
              />
            </Flex>
          </Flex>

          {/* Thanh thao tác khi đã chọn dòng */}
          {selectedRows.length > 0 && (
            <Flex
              justify="space-between"
              align="center"
              gap="small"
              wrap
              style={{
                padding: `${token.paddingXS}px ${token.paddingSM}px`,
                background: token.colorPrimaryBg,
                borderRadius: token.borderRadius,
              }}
            >
              <Typography.Text strong>
                {t("registrations.selected", { count: selectedRows.length })}
              </Typography.Text>
              <Flex gap="small">
                <Button
                  type="primary"
                  disabled={selectedPendingCount === 0}
                  loading={approveRegistrations.isPending}
                  onClick={approve}
                >
                  {t("registrations.approve")}
                </Button>
                <Button danger loading={rejectRegistrations.isPending} onClick={confirmReject}>
                  {t("registrations.reject")}
                </Button>
              </Flex>
            </Flex>
          )}

          {/* Bảng */}
          <RegistrationTable
            registrationPage={registrationPage}
            ticketTypeNames={ticketTypeNames}
            isWaitlistTab={isWaitlistTab}
            isLoading={registrationsQuery.isFetching}
            emptyText={emptyText}
            selectedRows={selectedRows}
            onSelect={(rows) => setSelection({ filtersKey, rows })}
            onPageChange={setPage}
          />

          {/* Ghi chú tab danh sách chờ */}
          {isWaitlistTab && (
            <Typography.Text type="secondary">{t("registrations.waitlistNote")}</Typography.Text>
          )}
        </Flex>
      </Card>
    </>
  );
}
