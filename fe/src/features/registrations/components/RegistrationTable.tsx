// RegistrationTable.tsx — bảng đăng ký có chọn nhiều dòng và phân trang (20 dòng / trang, theo total).
// Tab "Danh sách chờ" đổi cột Chế độ ăn + Quan tâm thành Vị trí chờ. Chỉ dòng chờ duyệt / đang chờ chọn được.
import { Flex, Table, Typography, type TableColumnsType } from "antd";
import { useTranslation } from "react-i18next";
import { getAllergyText, formatRegisteredAt } from "../registrationText";
import type { RegistrationListItem, RegistrationPage } from "../types";
import { RegistrationStatusTag } from "./RegistrationStatusTag";

// Cột ngắn không xuống dòng giữa chữ.
const noWrap = { whiteSpace: "nowrap" } as const;

type RegistrationTableProps = {
  registrationPage: RegistrationPage;
  // Id loại vé → tên theo ngôn ngữ đang chọn.
  ticketTypeNames: Map<string, string>;
  isWaitlistTab: boolean;
  isLoading: boolean;
  emptyText: string;
  selectedRows: RegistrationListItem[];
  onSelect: (rows: RegistrationListItem[]) => void;
  onPageChange: (page: number) => void;
};

export function RegistrationTable({
  registrationPage,
  ticketTypeNames,
  isWaitlistTab,
  isLoading,
  emptyText,
  selectedRows,
  onSelect,
  onPageChange,
}: RegistrationTableProps) {
  const { t } = useTranslation();

  // ---------- CỘT ----------

  const personColumn: TableColumnsType<RegistrationListItem>[number] = {
    // Họ tên đậm; dưới: email · đơn vị
    key: "person",
    title: t("registrations.columns.person"),
    render: (_, registration) => (
      <Flex vertical>
        <Typography.Text strong>{registration.fullName}</Typography.Text>
        <Typography.Text type="secondary">
          {registration.organization
            ? `${registration.email} · ${registration.organization}`
            : registration.email}
        </Typography.Text>
      </Flex>
    ),
  };

  const ticketTypeColumn: TableColumnsType<RegistrationListItem>[number] = {
    key: "ticketType",
    title: t("registrations.columns.ticketType"),
    render: (_, registration) => ticketTypeNames.get(registration.ticketTypeId) ?? "—",
  };

  const createdAtColumn: TableColumnsType<RegistrationListItem>[number] = {
    key: "createdAt",
    title: t("registrations.columns.createdAt"),
    onCell: () => ({ style: noWrap }),
    render: (_, registration) => formatRegisteredAt(registration.createdAt),
  };

  const statusColumn: TableColumnsType<RegistrationListItem>[number] = {
    key: "status",
    title: t("registrations.columns.status"),
    render: (_, registration) => (
      <RegistrationStatusTag
        status={registration.status}
        // Tab Danh sách chờ đã có cột Vị trí chờ → nhãn không ghi lại vị trí
        waitlistPosition={isWaitlistTab ? null : registration.waitlistPosition}
      />
    ),
  };

  const columns: TableColumnsType<RegistrationListItem> = [personColumn, ticketTypeColumn];

  if (isWaitlistTab) {
    columns.push({
      key: "position",
      title: t("registrations.columns.position"),
      align: "right",
      render: (_, registration) => registration.waitlistPosition ?? "—",
    });
  } else {
    columns.push(
      {
        // Mặn / Chay; dưới: dị ứng
        key: "meal",
        title: t("registrations.columns.meal"),
        render: (_, registration) => (
          <Flex vertical>
            <Typography.Text>{t(`registrations.diet.${registration.dietType}`)}</Typography.Text>
            {registration.allergies.length > 0 && (
              <Typography.Text type="secondary">
                {getAllergyText(t, registration.allergies)}
              </Typography.Text>
            )}
          </Flex>
        ),
      },
      {
        key: "interest",
        title: t("registrations.columns.interest"),
        dataIndex: "interestCount",
        align: "right",
      },
    );
  }

  columns.push(createdAtColumn, statusColumn);

  // ---------- CHỌN DÒNG ----------

  const selectedIds: string[] = [];
  for (const row of selectedRows) {
    selectedIds.push(row.id);
  }

  return (
    <Table<RegistrationListItem>
      rowKey="id"
      dataSource={registrationPage.items}
      columns={columns}
      loading={isLoading}
      scroll={{ x: "max-content" }}
      locale={{ emptyText }}
      rowSelection={{
        selectedRowKeys: selectedIds,
        onChange: (_, rows) => onSelect(rows),
        // Đã duyệt / bị từ chối / đã hủy không còn thao tác nào
        getCheckboxProps: (registration) => ({
          disabled: registration.status !== "Pending" && registration.status !== "Waitlisted",
          "aria-label": registration.fullName,
        }),
      }}
      pagination={{
        current: registrationPage.page,
        pageSize: registrationPage.pageSize,
        total: registrationPage.total,
        showSizeChanger: false,
        hideOnSinglePage: true,
        onChange: onPageChange,
      }}
    />
  );
}
