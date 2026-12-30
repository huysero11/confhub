// ServiceItemModal.tsx — hộp thêm / sửa mặt hàng (BR90–BR92). Hàng cho thuê có thêm 2 ô "Mỗi phòng cần", "Đã có sẵn".
// Có serviceItem → sửa: loại khóa lại. Trang chỉ vẽ hộp khi đang mở → mỗi lần mở là form và lỗi mới.
import {
  Alert,
  App,
  Col,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Segmented,
  Select,
  theme,
} from "antd";
import { useTranslation } from "react-i18next";
import { useFormErrors, type FormErrorOptions } from "@/features/auth/hooks/useFormErrors";
import { formatThousands, parseThousands } from "@/features/ticketTypes/priceText";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useAddServiceItem, useUpdateServiceItem } from "../hooks/useServiceItemMutations";
import { useSuppliers } from "../hooks/useServices";
import {
  MAX_AVAILABLE_QUANTITY,
  MAX_ITEM_NAME_LENGTH,
  MAX_QUANTITY_PER_ROOM,
  MAX_UNIT_PRICE,
} from "../serviceLimits";
import type { CreateServiceItemRequest, ServiceItem, ServiceItemKind } from "../types";

const serviceItemErrorOptions: FormErrorOptions = {
  codeFields: { ServiceItemNameTaken: "nameVi" },
};

type ServiceItemModalProps = {
  conferenceId: string;
  serviceItem?: ServiceItem;
  onClose: () => void;
};

export function ServiceItemModal({ conferenceId, serviceItem, onClose }: ServiceItemModalProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const { message } = App.useApp();
  const [form] = Form.useForm<CreateServiceItemRequest>();
  const initialKind: ServiceItemKind = serviceItem?.kind ?? "Consumable";
  const kind = Form.useWatch("kind", form) ?? initialKind;
  const suppliersQuery = useSuppliers(conferenceId);
  const addServiceItem = useAddServiceItem(conferenceId);
  const updateServiceItem = useUpdateServiceItem(conferenceId);

  // Thêm hay sửa dùng chung form, chỉ khác mutation
  const mutation = serviceItem ? updateServiceItem : addServiceItem;
  const alertError = useFormErrors(form, mutation.error, serviceItemErrorOptions);
  const title = serviceItem ? t("services.catalog.editTitle") : t("services.catalog.addTitle");
  const isRental = kind === "Rental";

  // ---------- NHÀ CUNG CẤP ----------

  const supplierOptions = [];
  for (const supplier of suppliersQuery.data ?? []) {
    supplierOptions.push({
      value: supplier.id,
      label: supplier.organization
        ? `${supplier.organization} — ${supplier.fullName}`
        : supplier.fullName,
    });
  }

  // Nhà cung cấp của mặt hàng đang sửa đã bị khóa → không còn trong danh sách, vẫn phải hiện đúng tên
  if (
    serviceItem &&
    suppliersQuery.data &&
    !supplierOptions.some((option) => option.value === serviceItem.supplierId)
  ) {
    supplierOptions.push({ value: serviceItem.supplierId, label: serviceItem.supplierName });
  }

  // ---------- GỬI ----------

  function submit(fields: CreateServiceItemRequest) {
    if (mutation.isPending) {
      return;
    }

    const request = {
      nameVi: fields.nameVi.trim(),
      nameEn: fields.nameEn.trim(),
      unitPrice: fields.unitPrice,
      quantityPerRoom: isRental ? fields.quantityPerRoom : null,
      availableQuantity: isRental ? fields.availableQuantity : null,
      supplierId: fields.supplierId,
    };
    const onSuccess = () => {
      void message.success(t("services.catalog.saved"));
      onClose();
    };

    if (serviceItem) {
      updateServiceItem.mutate({ serviceItemId: serviceItem.id, request }, { onSuccess });
    } else {
      addServiceItem.mutate({ ...request, kind }, { onSuccess });
    }
  }

  const nameRules = [
    { required: true, whitespace: true, message: t("validation.NotEmptyValidator") },
    {
      max: MAX_ITEM_NAME_LENGTH,
      transform: (name: string | undefined) => name?.trim(),
      message: t("validation.maxLength", { max: MAX_ITEM_NAME_LENGTH }),
    },
  ];

  return (
    <Modal
      open
      title={title}
      okText={t("common.save")}
      cancelText={t("common.cancel")}
      confirmLoading={mutation.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      // Bấm ra ngoài hộp không đóng, tránh mất dữ liệu đang nhập
      maskClosable={false}
    >
      <Form
        form={form}
        aria-label={title}
        layout="vertical"
        initialValues={{
          kind: initialKind,
          nameVi: serviceItem?.nameVi,
          nameEn: serviceItem?.nameEn,
          unitPrice: serviceItem?.unitPrice,
          supplierId: serviceItem?.supplierId,
          quantityPerRoom: serviceItem?.quantityPerRoom ?? 1,
          availableQuantity: serviceItem?.availableQuantity ?? 0,
        }}
        onFinish={submit}
        disabled={mutation.isPending}
      >
        {/* Lỗi không gắn được vào ô nào */}
        {alertError && (
          <Form.Item>
            <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />
          </Form.Item>
        )}

        {/* Loại: quyết định cách đếm số lượng ở T6.3 */}
        <Form.Item
          name="kind"
          label={t("services.catalog.columns.kind")}
          extra={
            serviceItem ? t("services.catalog.kindLocked") : t(`services.catalog.kindHint.${kind}`)
          }
        >
          <Segmented
            disabled={serviceItem !== undefined}
            options={[
              { value: "Consumable", label: t("services.kind.Consumable") },
              { value: "Rental", label: t("services.kind.Rental") },
            ]}
          />
        </Form.Item>

        {/* Tên 2 thứ tiếng (BR17) */}
        <Row gutter={token.marginMD}>
          <Col xs={24} sm={12}>
            <Form.Item name="nameVi" label={t("services.catalog.nameVi")} rules={nameRules}>
              <Input />
            </Form.Item>
          </Col>
          <Col xs={24} sm={12}>
            <Form.Item name="nameEn" label={t("services.catalog.nameEn")} rules={nameRules}>
              <Input />
            </Form.Item>
          </Col>
        </Row>

        {/* Đơn giá, nhà cung cấp */}
        <Row gutter={token.marginMD}>
          <Col xs={24} sm={12}>
            <Form.Item
              name="unitPrice"
              label={
                isRental ? t("services.catalog.pricePerDay") : t("services.catalog.pricePerServing")
              }
              extra={t("services.catalog.priceHint")}
              rules={[
                { required: true, message: t("validation.NotEmptyValidator") },
                {
                  type: "integer",
                  min: 0,
                  max: MAX_UNIT_PRICE,
                  message: t("validation.PriceRange"),
                },
              ]}
            >
              <InputNumber<number>
                min={0}
                step={10_000}
                precision={0}
                formatter={formatThousands}
                parser={parseThousands}
                suffix="₫"
                style={{ width: "100%" }}
              />
            </Form.Item>
          </Col>
          <Col xs={24} sm={12}>
            <Form.Item
              name="supplierId"
              label={t("services.catalog.columns.supplier")}
              rules={[{ required: true, message: t("validation.NotEmptyValidator") }]}
            >
              <Select
                showSearch
                optionFilterProp="label"
                loading={suppliersQuery.isPending}
                options={supplierOptions}
                notFoundContent={t("services.catalog.noSuppliers")}
              />
            </Form.Item>
          </Col>
        </Row>

        {/* Chỉ hàng cho thuê: số mỗi phòng, số đã có sẵn */}
        {isRental && (
          <Row gutter={token.marginMD}>
            <Col xs={24} sm={12}>
              <Form.Item
                name="quantityPerRoom"
                label={t("services.catalog.quantityPerRoom")}
                extra={t("services.catalog.quantityPerRoomHint")}
                rules={[
                  { required: true, message: t("validation.NotEmptyValidator") },
                  {
                    type: "integer",
                    min: 0,
                    max: MAX_QUANTITY_PER_ROOM,
                    message: t("validation.QuantityPerRoomRange"),
                  },
                ]}
              >
                <InputNumber precision={0} style={{ width: "100%" }} />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12}>
              <Form.Item
                name="availableQuantity"
                label={t("services.catalog.available")}
                extra={t("services.catalog.availableHint")}
                rules={[
                  { required: true, message: t("validation.NotEmptyValidator") },
                  {
                    type: "integer",
                    min: 0,
                    max: MAX_AVAILABLE_QUANTITY,
                    message: t("validation.AvailableRange"),
                  },
                ]}
              >
                <InputNumber precision={0} style={{ width: "100%" }} />
              </Form.Item>
            </Col>
          </Row>
        )}

        {/* Nút gửi ẩn: nhấn Enter trong ô là lưu (nút Lưu thật nằm ở chân hộp, ngoài form) */}
        <button type="submit" hidden />
      </Form>
    </Modal>
  );
}
