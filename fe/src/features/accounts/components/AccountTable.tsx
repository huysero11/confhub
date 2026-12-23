// AccountTable.tsx — bảng tài khoản, phân trang 20 dòng (theo total). Nút thao tác theo trạng thái từng dòng:
// chờ duyệt → Duyệt / Từ chối; đang hoạt động → Khóa; đã khóa → Mở khóa; chưa xác thực email → không có.
// Tab "Tất cả" hiện cột Trạng thái, các tab khác (đã biết trạng thái) hiện cột Đăng ký lúc.
import { Button, Flex, Table, Typography, type TableColumnsType } from "antd";
import { useTranslation } from "react-i18next";
import { DISPLAY_DATE_TIME_FORMAT, fromVenueIso } from "@/features/conferences/venueTime";
import type { AccountListItem, AccountPage } from "../types";
import { AccountStatusTag } from "./AccountStatusTag";

// Cột ngắn không xuống dòng giữa chữ.
const noWrap = { whiteSpace: "nowrap" } as const;

type AccountTableProps = {
  accountPage: AccountPage;
  isAllTab: boolean;
  isLoading: boolean;
  emptyText: string;
  // Tài khoản đang đăng nhập: không hiện nút Khóa ở dòng này (BR87).
  currentUserId: string | undefined;
  // Tài khoản đang chờ kết quả duyệt / mở khóa: nút ở dòng đó quay.
  busyAccountId: string | null;
  onApprove: (account: AccountListItem) => void;
  onReject: (account: AccountListItem) => void;
  onLock: (account: AccountListItem) => void;
  onUnlock: (account: AccountListItem) => void;
  onPageChange: (page: number) => void;
};

export function AccountTable({
  accountPage,
  isAllTab,
  isLoading,
  emptyText,
  currentUserId,
  busyAccountId,
  onApprove,
  onReject,
  onLock,
  onUnlock,
  onPageChange,
}: AccountTableProps) {
  const { t } = useTranslation();

  // ---------- NÚT THAO TÁC ----------

  function renderActions(account: AccountListItem) {
    const isBusy = busyAccountId === account.id;

    if (account.status === "PendingApproval") {
      return (
        <Flex gap="small" justify="end">
          <Button type="primary" size="small" loading={isBusy} onClick={() => onApprove(account)}>
            {t("accounts.approve")}
          </Button>
          <Button danger size="small" disabled={isBusy} onClick={() => onReject(account)}>
            {t("accounts.reject")}
          </Button>
        </Flex>
      );
    }

    if (account.status === "Active" && account.id !== currentUserId) {
      return (
        <Button danger size="small" onClick={() => onLock(account)}>
          {t("accounts.lock")}
        </Button>
      );
    }

    if (account.status === "Locked") {
      return (
        <Button size="small" loading={isBusy} onClick={() => onUnlock(account)}>
          {t("accounts.unlock")}
        </Button>
      );
    }

    return null;
  }

  // ---------- CỘT ----------

  const columns: TableColumnsType<AccountListItem> = [
    {
      key: "person",
      title: t("accounts.columns.person"),
      render: (_, account) => (
        <Flex vertical>
          <Typography.Text strong>{account.fullName}</Typography.Text>
          <Typography.Text type="secondary">{account.email}</Typography.Text>
        </Flex>
      ),
    },
    {
      key: "role",
      title: t("accounts.columns.role"),
      onCell: () => ({ style: noWrap }),
      render: (_, account) => t(`role.${account.role}.name`),
    },
    {
      key: "organization",
      title: t("accounts.columns.organization"),
      render: (_, account) => account.organization ?? "—",
    },
  ];

  if (isAllTab) {
    columns.push({
      key: "status",
      title: t("accounts.columns.status"),
      render: (_, account) => <AccountStatusTag status={account.status} />,
    });
  } else {
    columns.push({
      key: "createdAt",
      title: t("accounts.columns.createdAt"),
      onCell: () => ({ style: noWrap }),
      render: (_, account) => fromVenueIso(account.createdAt).format(DISPLAY_DATE_TIME_FORMAT),
    });
  }

  columns.push({
    key: "actions",
    title: t("common.actions"),
    align: "right",
    render: (_, account) => renderActions(account),
  });

  return (
    <Table<AccountListItem>
      rowKey="id"
      dataSource={accountPage.items}
      columns={columns}
      loading={isLoading}
      scroll={{ x: "max-content" }}
      locale={{ emptyText }}
      pagination={{
        current: accountPage.page,
        pageSize: accountPage.pageSize,
        total: accountPage.total,
        showSizeChanger: false,
        hideOnSinglePage: true,
        onChange: onPageChange,
      }}
    />
  );
}
