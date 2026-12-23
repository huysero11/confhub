// AccountsPage.tsx — trang Tài khoản của quản trị viên (/admin/accounts, cần Account.Manage):
// tab trạng thái, lọc vai trò, tìm, bảng có nút Duyệt / Từ chối / Khóa / Mở khóa, hộp tạo tài khoản.
// Bộ lọc nằm trên địa chỉ trang (useAccountFilters).
import { useState } from "react";
import { App, Button, Card, Flex, Input, Segmented, Select } from "antd";
import { PlusOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { PageHeader } from "@/components/PageHeader";
import { useAuthSession } from "@/features/auth/hooks/useAuthSession";
import { ConferenceQueryFallback } from "@/features/conferences/components/ConferenceQueryFallback";
import { getErrorMessage } from "@/i18n/errorMessage";
import type { RoleCode } from "@/lib/authSession";
import { accountRoles, accountTabs } from "../accountOptions";
import { AccountTable } from "../components/AccountTable";
import { CreateAccountModal } from "../components/CreateAccountModal";
import { RejectAccountModal } from "../components/RejectAccountModal";
import { useAccountFilters } from "../hooks/useAccountFilters";
import { useApproveAccount, useLockAccount, useUnlockAccount } from "../hooks/useAccountMutations";
import { useAccounts } from "../hooks/useAccounts";
import type { AccountListItem, AccountTab } from "../types";

export function AccountsPage() {
  const { t } = useTranslation();
  const { message, modal } = App.useApp();
  const session = useAuthSession();
  const { filters, setStatus, setRole, setSearchText, setPage } = useAccountFilters();
  const accountsQuery = useAccounts(filters);
  const approveAccount = useApproveAccount();
  const lockAccount = useLockAccount();
  const unlockAccount = useUnlockAccount();
  const [rejectingAccount, setRejectingAccount] = useState<AccountListItem | null>(null);
  const [isCreateOpen, setIsCreateOpen] = useState(false);
  const accountPage = accountsQuery.data;

  if (!accountPage) {
    return (
      <ConferenceQueryFallback
        error={accountsQuery.error}
        onRetry={() => void accountsQuery.refetch()}
      />
    );
  }

  // ---------- THAO TÁC TRÊN MỘT DÒNG ----------

  const rowCount = accountPage.items.length;

  // Xử lý xong dòng cuối cùng của trang thì trang đó trống → lùi về trang trước.
  // Tab "Tất cả" không cần: dòng chỉ đổi trạng thái, không rời bảng.
  function leaveEmptyPage() {
    if (filters.status !== "All" && rowCount === 1 && filters.page > 1) {
      setPage(filters.page - 1);
    }
  }

  function approve(account: AccountListItem) {
    approveAccount.mutate(account.id, {
      onSuccess: () => {
        void message.success(t("accounts.approved", { name: account.fullName }));
        leaveEmptyPage();
      },
      onError: (failure) => void message.error(getErrorMessage(t, failure)),
    });
  }

  function unlock(account: AccountListItem) {
    unlockAccount.mutate(account.id, {
      onSuccess: () => {
        void message.success(t("accounts.unlocked", { name: account.fullName }));
        leaveEmptyPage();
      },
      onError: (failure) => void message.error(getErrorMessage(t, failure)),
    });
  }

  // Khóa làm người đó mất mọi phiên đăng nhập → hỏi xác nhận trước.
  function confirmLock(account: AccountListItem) {
    void modal.confirm({
      title: t("accounts.lockTitle", { name: account.fullName }),
      content: t("accounts.lockBody"),
      okText: t("accounts.lock"),
      okButtonProps: { danger: true },
      cancelText: t("common.cancel"),
      onOk: async () => {
        try {
          await lockAccount.mutateAsync(account.id);
          void message.success(t("accounts.locked", { name: account.fullName }));
          leaveEmptyPage();
        } catch (failure) {
          void message.error(getErrorMessage(t, failure));
        }
      },
    });
  }

  // Dòng có nút đang quay
  let busyAccountId: string | null = null;
  if (approveAccount.isPending) {
    busyAccountId = approveAccount.variables;
  } else if (unlockAccount.isPending) {
    busyAccountId = unlockAccount.variables;
  }

  // ---------- TAB, VAI TRÒ ----------

  const tabOptions = [];
  for (const tab of accountTabs) {
    const label = t(`accounts.tabs.${tab}`);
    // Chỉ tab Chờ duyệt ghi số: đó là việc cần làm
    const hasCount = tab === "PendingApproval";
    tabOptions.push({
      value: tab,
      label: hasCount ? `${label} (${accountPage.pendingCount})` : label,
    });
  }

  const roleOptions: { value: RoleCode | ""; label: string }[] = [
    { value: "", label: t("accounts.allRoles") },
  ];
  for (const role of accountRoles) {
    roleOptions.push({ value: role, label: t(`role.${role}.name`) });
  }

  const isFiltered = filters.q !== "" || filters.role !== null;

  return (
    <>
      <PageHeader
        title={t("accounts.title")}
        extra={
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setIsCreateOpen(true)}>
            {t("accounts.create")}
          </Button>
        }
      />

      <Card>
        <Flex vertical gap="middle">
          {/* Tab trạng thái + lọc vai trò + tìm */}
          <Flex justify="space-between" gap="middle" wrap>
            <div style={{ maxWidth: "100%", overflowX: "auto" }}>
              <Segmented<AccountTab>
                options={tabOptions}
                value={filters.status}
                onChange={setStatus}
              />
            </div>
            <Flex gap="small" wrap>
              <Select<RoleCode | "">
                aria-label={t("accounts.columns.role")}
                value={filters.role ?? ""}
                options={roleOptions}
                onChange={(role) => setRole(role || null)}
                style={{ minWidth: 180 }}
              />
              <Input.Search
                // Địa chỉ đổi (quay lại, đổi tab) thì ô tìm hiện đúng chữ đang lọc
                key={filters.q}
                defaultValue={filters.q}
                placeholder={t("accounts.search")}
                aria-label={t("accounts.search")}
                maxLength={100}
                allowClear
                onSearch={setSearchText}
                style={{ width: 280 }}
              />
            </Flex>
          </Flex>

          {/* Bảng */}
          <AccountTable
            accountPage={accountPage}
            isAllTab={filters.status === "All"}
            isLoading={accountsQuery.isFetching}
            emptyText={isFiltered ? t("accounts.noMatch") : t(`accounts.empty.${filters.status}`)}
            currentUserId={session?.user.id}
            busyAccountId={busyAccountId}
            onApprove={approve}
            onReject={setRejectingAccount}
            onLock={confirmLock}
            onUnlock={unlock}
            onPageChange={setPage}
          />
        </Flex>
      </Card>

      {/* Hộp từ chối, hộp tạo tài khoản */}
      {rejectingAccount && (
        <RejectAccountModal
          account={rejectingAccount}
          onClose={() => setRejectingAccount(null)}
          onRejected={() => {
            setRejectingAccount(null);
            leaveEmptyPage();
          }}
        />
      )}
      {isCreateOpen && <CreateAccountModal onClose={() => setIsCreateOpen(false)} />}
    </>
  );
}
