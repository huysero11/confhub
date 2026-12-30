// AddEquipmentModal.tsx — hộp ban tổ chức tự thêm thiết bị cho một phiên (BR98: duyệt luôn, không cần diễn giả xin).
import { Alert, App, Form, InputNumber, Modal, Select } from "antd";
import { useTranslation } from "react-i18next";
import { useFormErrors, type FormErrorOptions } from "@/features/auth/hooks/useFormErrors";
import { useSessions } from "@/features/sessions/hooks/useSessions";
import { getSessionTitle } from "@/features/sessions/sessionText";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useAddEquipment } from "../hooks/useEquipmentRequestMutations";
import { MAX_EQUIPMENT_QUANTITY } from "../serviceLimits";
import { getItemName } from "../serviceText";
import type { AddEquipmentRequest, ServiceItem } from "../types";

const equipmentErrorOptions: FormErrorOptions = {
  codeFields: { EquipmentAlreadyRequested: "serviceItemId" },
};

type AddEquipmentModalProps = {
  conferenceId: string;
  serviceItems: ServiceItem[];
  onClose: () => void;
};

export function AddEquipmentModal({ conferenceId, serviceItems, onClose }: AddEquipmentModalProps) {
  const { t, i18n } = useTranslation();
  const { message } = App.useApp();
  const [form] = Form.useForm<AddEquipmentRequest>();
  const sessionsQuery = useSessions(conferenceId);
  const addEquipment = useAddEquipment(conferenceId);
  const alertError = useFormErrors(form, addEquipment.error, equipmentErrorOptions);

  const sessionOptions = [];
  for (const session of sessionsQuery.data ?? []) {
    sessionOptions.push({ value: session.id, label: getSessionTitle(session, i18n.language) });
  }

  const itemOptions = [];
  for (const serviceItem of serviceItems) {
    if (serviceItem.kind === "Rental") {
      itemOptions.push({ value: serviceItem.id, label: getItemName(serviceItem, i18n.language) });
    }
  }

  function submit(fields: AddEquipmentRequest) {
    if (addEquipment.isPending) {
      return;
    }

    addEquipment.mutate(fields, {
      onSuccess: () => {
        void message.success(t("services.requests.added"));
        onClose();
      },
    });
  }

  const requiredRules = [{ required: true, message: t("validation.NotEmptyValidator") }];

  return (
    <Modal
      open
      title={t("services.requests.addTitle")}
      okText={t("services.requests.addOk")}
      cancelText={t("common.cancel")}
      confirmLoading={addEquipment.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      maskClosable={false}
    >
      <Form
        form={form}
        aria-label={t("services.requests.addTitle")}
        layout="vertical"
        initialValues={{ quantity: 1 }}
        onFinish={submit}
        disabled={addEquipment.isPending}
      >
        {/* Lỗi không gắn được vào ô nào */}
        {alertError && (
          <Form.Item>
            <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />
          </Form.Item>
        )}

        <Form.Item
          name="sessionId"
          label={t("services.requests.columns.session")}
          rules={requiredRules}
        >
          <Select
            showSearch
            optionFilterProp="label"
            loading={sessionsQuery.isPending}
            options={sessionOptions}
          />
        </Form.Item>
        <Form.Item
          name="serviceItemId"
          label={t("services.requests.columns.item")}
          rules={requiredRules}
        >
          <Select options={itemOptions} notFoundContent={t("services.requests.noRental")} />
        </Form.Item>
        <Form.Item
          name="quantity"
          label={t("services.requests.columns.quantity")}
          extra={t("services.requests.quantityHint")}
          rules={[
            ...requiredRules,
            {
              type: "integer",
              min: 1,
              max: MAX_EQUIPMENT_QUANTITY,
              message: t("validation.EquipmentQuantityRange"),
            },
          ]}
        >
          <InputNumber precision={0} style={{ width: "100%" }} />
        </Form.Item>

        {/* Nút gửi ẩn: nhấn Enter trong ô là thêm */}
        <button type="submit" hidden />
      </Form>
    </Modal>
  );
}
