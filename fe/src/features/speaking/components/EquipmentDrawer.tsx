// EquipmentDrawer.tsx — ngăn kéo "Thiết bị" của một phiên đã nhận lời (UC23): mức chuẩn mỗi phòng, các yêu cầu đã
// gửi (sửa số lượng / rút khi còn chờ duyệt — BR97) và form xin thêm. Chỉ vẽ khi đang mở.
import { useState } from "react";
import {
  Alert,
  App,
  Button,
  Divider,
  Drawer,
  Empty,
  Flex,
  Form,
  InputNumber,
  Popconfirm,
  Select,
  Skeleton,
  Typography,
} from "antd";
import { useTranslation } from "react-i18next";
import { EquipmentStatusTag } from "@/features/services/components/EquipmentStatusTag";
import { MAX_EQUIPMENT_QUANTITY } from "@/features/services/serviceLimits";
import { getItemName } from "@/features/services/serviceText";
import { getSessionTitle } from "@/features/sessions/sessionText";
import { getErrorMessage } from "@/i18n/errorMessage";
import {
  useRequestEquipment,
  useSessionEquipment,
  useUpdateEquipmentRequest,
  useWithdrawEquipmentRequest,
} from "../hooks/useSessionEquipment";
import type {
  MyEquipmentRequest,
  MyInvitation,
  NewEquipmentRequest,
  SessionEquipment,
} from "../types";

type EquipmentDrawerProps = {
  invitation: MyInvitation;
  onClose: () => void;
};

export function EquipmentDrawer({ invitation, onClose }: EquipmentDrawerProps) {
  const { t, i18n } = useTranslation();
  const equipmentQuery = useSessionEquipment(invitation.sessionId);
  const equipment = equipmentQuery.data;

  return (
    <Drawer
      open
      title={t("speaking.equipment.title", { title: getSessionTitle(invitation, i18n.language) })}
      onClose={onClose}
    >
      {!equipment && equipmentQuery.error && (
        <Alert type="error" showIcon message={getErrorMessage(t, equipmentQuery.error)} />
      )}
      {!equipment && !equipmentQuery.error && <Skeleton active />}
      {equipment && equipment.items.length === 0 && (
        <Empty description={t("speaking.equipment.noItems")} />
      )}
      {equipment && equipment.items.length > 0 && (
        <EquipmentContent sessionId={invitation.sessionId} equipment={equipment} />
      )}
    </Drawer>
  );
}

// ---------- NỘI DUNG ----------

type EquipmentContentProps = {
  sessionId: string;
  equipment: SessionEquipment;
};

// Helper của EquipmentDrawer (cùng file): vẽ khi đã có dữ liệu.
function EquipmentContent({ sessionId, equipment }: EquipmentContentProps) {
  const { t, i18n } = useTranslation();
  const requestedItemIds = equipment.requests.map((request) => request.serviceItemId);

  // "2 Micro, 1 Máy chiếu" — thiết bị phòng nào cũng có
  const standardTexts = [];
  for (const item of equipment.items) {
    if (item.quantityPerRoom > 0) {
      standardTexts.push(`${item.quantityPerRoom} ${getItemName(item, i18n.language)}`);
    }
  }

  // Mỗi mặt hàng một yêu cầu → món đã xin thì sửa số lượng ở trên, không có trong ô chọn
  const itemOptions = [];
  for (const item of equipment.items) {
    if (!requestedItemIds.includes(item.id)) {
      itemOptions.push({ value: item.id, label: getItemName(item, i18n.language) });
    }
  }

  function findItemName(request: MyEquipmentRequest) {
    const item = equipment.items.find((candidate) => candidate.id === request.serviceItemId);

    return item ? getItemName(item, i18n.language) : "";
  }

  return (
    <Flex vertical gap="middle">
      <Typography.Text type="secondary">
        {standardTexts.length > 0
          ? t("speaking.equipment.standard", { items: standardTexts.join(", ") })
          : t("speaking.equipment.noStandard")}
      </Typography.Text>

      {/* Yêu cầu đã gửi */}
      {equipment.requests.map((request) => (
        <RequestRow
          // Số lượng vừa lưu đổi thì vẽ lại dòng (thoát chế độ sửa)
          key={`${request.id}-${request.quantity}-${request.status}`}
          sessionId={sessionId}
          request={request}
          itemName={findItemName(request)}
          canEdit={equipment.canEdit && request.status === "Pending"}
        />
      ))}

      {/* Xin thêm */}
      {equipment.canEdit && itemOptions.length > 0 && (
        <>
          <Divider style={{ margin: 0 }} />
          <NewRequestForm
            // Gửi xong thì form trống lại
            key={requestedItemIds.length}
            sessionId={sessionId}
            itemOptions={itemOptions}
          />
        </>
      )}
      {!equipment.canEdit && (
        <Alert type="info" showIcon message={t("errors.ConferenceFinished")} />
      )}
    </Flex>
  );
}

// ---------- MỘT YÊU CẦU ----------

type RequestRowProps = {
  sessionId: string;
  request: MyEquipmentRequest;
  itemName: string;
  canEdit: boolean;
};

function RequestRow({ sessionId, request, itemName, canEdit }: RequestRowProps) {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const updateRequest = useUpdateEquipmentRequest(sessionId);
  const withdrawRequest = useWithdrawEquipmentRequest(sessionId);
  // null: đang xem; có số: đang sửa số lượng
  const [editedQuantity, setEditedQuantity] = useState<number | null>(null);

  function save(quantity: number) {
    updateRequest.mutate(
      { equipmentRequestId: request.id, quantity },
      {
        onSuccess: () => {
          setEditedQuantity(null);
          void message.success(t("speaking.equipment.saved"));
        },
        onError: (failure) => void message.error(getErrorMessage(t, failure)),
      },
    );
  }

  async function withdraw() {
    try {
      await withdrawRequest.mutateAsync(request.id);
      void message.success(t("speaking.equipment.withdrawn"));
    } catch (failure) {
      void message.error(getErrorMessage(t, failure));
    }
  }

  return (
    <Flex justify="space-between" align="center" gap="small" wrap>
      <Flex align="center" gap="small" wrap>
        <Typography.Text strong>
          {editedQuantity === null ? `${itemName} × ${request.quantity}` : itemName}
        </Typography.Text>
        {editedQuantity === null && <EquipmentStatusTag status={request.status} />}
      </Flex>

      {canEdit && editedQuantity === null && (
        <Flex gap="small">
          <Button size="small" onClick={() => setEditedQuantity(request.quantity)}>
            {t("common.edit")}
          </Button>
          <Popconfirm
            title={t("speaking.equipment.withdrawTitle", { name: itemName })}
            okText={t("speaking.equipment.withdraw")}
            okButtonProps={{ danger: true }}
            cancelText={t("common.cancel")}
            onConfirm={withdraw}
          >
            <Button size="small" danger>
              {t("speaking.equipment.withdraw")}
            </Button>
          </Popconfirm>
        </Flex>
      )}

      {canEdit && editedQuantity !== null && (
        <Flex gap="small">
          <InputNumber<number>
            aria-label={t("speaking.equipment.quantity")}
            size="small"
            min={1}
            max={MAX_EQUIPMENT_QUANTITY}
            precision={0}
            value={editedQuantity}
            // Xóa trống ô thì giữ số cũ
            onChange={(quantity) => quantity !== null && setEditedQuantity(quantity)}
          />
          <Button size="small" onClick={() => setEditedQuantity(null)}>
            {t("common.cancel")}
          </Button>
          <Button
            size="small"
            type="primary"
            loading={updateRequest.isPending}
            onClick={() => save(editedQuantity)}
          >
            {t("common.save")}
          </Button>
        </Flex>
      )}
    </Flex>
  );
}

// ---------- XIN THÊM ----------

type NewRequestFormProps = {
  sessionId: string;
  itemOptions: { value: string; label: string }[];
};

function NewRequestForm({ sessionId, itemOptions }: NewRequestFormProps) {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const [form] = Form.useForm<NewEquipmentRequest>();
  const requestEquipment = useRequestEquipment(sessionId);

  function submit(fields: NewEquipmentRequest) {
    if (requestEquipment.isPending) {
      return;
    }

    requestEquipment.mutate(fields, {
      onSuccess: () => void message.success(t("speaking.equipment.sent")),
      onError: (failure) => void message.error(getErrorMessage(t, failure)),
    });
  }

  return (
    <Form
      form={form}
      aria-label={t("speaking.equipment.requestMore")}
      layout="vertical"
      initialValues={{ quantity: 1 }}
      onFinish={submit}
      disabled={requestEquipment.isPending}
    >
      <Typography.Title level={5}>{t("speaking.equipment.requestMore")}</Typography.Title>
      <Form.Item
        name="serviceItemId"
        label={t("speaking.equipment.item")}
        rules={[{ required: true, message: t("validation.NotEmptyValidator") }]}
      >
        <Select options={itemOptions} />
      </Form.Item>
      <Form.Item
        name="quantity"
        label={t("speaking.equipment.quantity")}
        rules={[
          { required: true, message: t("validation.NotEmptyValidator") },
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
      <Button type="primary" htmlType="submit" loading={requestEquipment.isPending}>
        {t("speaking.equipment.send")}
      </Button>
    </Form>
  );
}
