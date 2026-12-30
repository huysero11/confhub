// CatalogTab.tsx — tab "Danh mục" của trang Dịch vụ: bảng mặt hàng, sửa trong ServiceItemModal, xóa hỏi xác nhận.
// Nút "Thêm mặt hàng" nằm ở đầu trang (ServicesPage).
import { App, Button, Card, Empty, Popconfirm, Space, Table, Tag, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useDeleteServiceItem } from "../hooks/useServiceItemMutations";
import { formatMoney, getItemName } from "../serviceText";
import type { ServiceItem } from "../types";

// Cột số không xuống dòng giữa chữ.
const noWrap = { whiteSpace: "nowrap" } as const;

type CatalogTabProps = {
  conferenceId: string;
  serviceItems: ServiceItem[];
  isReadOnly: boolean;
  onEdit: (serviceItem: ServiceItem) => void;
};

export function CatalogTab({ conferenceId, serviceItems, isReadOnly, onEdit }: CatalogTabProps) {
  const { t, i18n } = useTranslation();
  const { message } = App.useApp();
  const deleteServiceItem = useDeleteServiceItem(conferenceId);

  async function removeServiceItem(serviceItem: ServiceItem) {
    try {
      await deleteServiceItem.mutateAsync(serviceItem.id);
      void message.success(t("services.catalog.deleted"));
    } catch (failure) {
      void message.error(getErrorMessage(t, failure));
    }
  }

  if (serviceItems.length === 0) {
    return <Empty description={t("services.catalog.empty")} />;
  }

  return (
    <Card>
      <Table<ServiceItem>
        rowKey="id"
        dataSource={serviceItems}
        pagination={false}
        scroll={{ x: "max-content" }}
        columns={[
          {
            key: "name",
            title: t("services.catalog.columns.name"),
            render: (_, serviceItem) => (
              <Typography.Text strong>{getItemName(serviceItem, i18n.language)}</Typography.Text>
            ),
          },
          {
            key: "kind",
            title: t("services.catalog.columns.kind"),
            render: (_, serviceItem) => <Tag>{t(`services.kind.${serviceItem.kind}`)}</Tag>,
          },
          {
            key: "supplier",
            title: t("services.catalog.columns.supplier"),
            dataIndex: "supplierName",
          },
          {
            key: "price",
            title: t("services.catalog.columns.price"),
            align: "right",
            onCell: () => ({ style: noWrap }),
            render: (_, serviceItem) => formatMoney(serviceItem.unitPrice, i18n.language),
          },
          {
            key: "quantityPerRoom",
            title: t("services.catalog.columns.quantityPerRoom"),
            align: "right",
            render: (_, serviceItem) => serviceItem.quantityPerRoom ?? "—",
          },
          {
            key: "available",
            title: t("services.catalog.columns.available"),
            align: "right",
            render: (_, serviceItem) => serviceItem.availableQuantity ?? "—",
          },
          {
            key: "actions",
            title: t("common.actions"),
            align: "right",
            hidden: isReadOnly,
            render: (_, serviceItem) => (
              <Space>
                <Button type="link" onClick={() => onEdit(serviceItem)}>
                  {t("common.edit")}
                </Button>
                <Popconfirm
                  title={t("services.catalog.deleteTitle", {
                    name: getItemName(serviceItem, i18n.language),
                  })}
                  okText={t("common.delete")}
                  cancelText={t("common.cancel")}
                  okButtonProps={{ danger: true }}
                  onConfirm={() => removeServiceItem(serviceItem)}
                >
                  <Button type="link" danger>
                    {t("common.delete")}
                  </Button>
                </Popconfirm>
              </Space>
            ),
          },
        ]}
      />
    </Card>
  );
}
