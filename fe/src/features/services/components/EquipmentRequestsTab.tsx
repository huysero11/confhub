// EquipmentRequestsTab.tsx — tab "Yêu cầu thiết bị" (UC24, BR98): duyệt (sửa được số lượng) / từ chối từng yêu cầu.
// Yêu cầu đã xử lý có nút "Đổi" để quyết định lại. Backend trả sẵn thứ tự: chờ duyệt lên đầu.
import { useState } from "react";
import { App, Button, Card, Empty, Flex, InputNumber, Table, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useReviewEquipmentRequest } from "../hooks/useEquipmentRequestMutations";
import { MAX_EQUIPMENT_QUANTITY } from "../serviceLimits";
import type { EquipmentRequest } from "../types";
import { EquipmentStatusTag } from "./EquipmentStatusTag";

type EquipmentRequestsTabProps = {
  conferenceId: string;
  requests: EquipmentRequest[];
  isReadOnly: boolean;
};

export function EquipmentRequestsTab({
  conferenceId,
  requests,
  isReadOnly,
}: EquipmentRequestsTabProps) {
  const { t, i18n } = useTranslation();
  const { message } = App.useApp();
  const reviewRequest = useReviewEquipmentRequest(conferenceId);
  // Số lượng đang sửa theo Id yêu cầu (chưa sửa thì lấy số diễn giả xin)
  const [quantities, setQuantities] = useState<Record<string, number>>({});
  // Yêu cầu đã xử lý đang được mở lại để đổi quyết định
  const [reopenedId, setReopenedId] = useState<string | null>(null);
  const isEnglish = i18n.language === "en";

  function review(request: EquipmentRequest, isApproved: boolean) {
    const quantity = quantities[request.id] ?? request.quantity;
    reviewRequest.mutate(
      { equipmentRequestId: request.id, request: { isApproved, quantity } },
      {
        onSuccess: () => {
          void message.success(
            isApproved ? t("services.requests.approved") : t("services.requests.rejected"),
          );
          setReopenedId(null);
        },
        onError: (failure) => void message.error(getErrorMessage(t, failure)),
      },
    );
  }

  function isEditing(request: EquipmentRequest) {
    return !isReadOnly && (request.status === "Pending" || reopenedId === request.id);
  }

  if (requests.length === 0) {
    return <Empty description={t("services.requests.empty")} />;
  }

  const reviewingId = reviewRequest.isPending ? reviewRequest.variables.equipmentRequestId : null;

  return (
    <Flex vertical gap="middle">
      <Card>
        <Table<EquipmentRequest>
          rowKey="id"
          dataSource={requests}
          pagination={false}
          scroll={{ x: "max-content" }}
          columns={[
            {
              // Tiêu đề phiên; dưới: các diễn giả đã nhận lời
              key: "session",
              title: t("services.requests.columns.session"),
              render: (_, request) => (
                <Flex vertical>
                  <Typography.Text strong>
                    {isEnglish ? request.sessionTitleEn : request.sessionTitleVi}
                  </Typography.Text>
                  <Typography.Text type="secondary">
                    {request.speakerNames.join(", ")}
                  </Typography.Text>
                </Flex>
              ),
            },
            {
              key: "item",
              title: t("services.requests.columns.item"),
              render: (_, request) =>
                isEnglish ? request.serviceItemNameEn : request.serviceItemNameVi,
            },
            {
              key: "quantity",
              title: t("services.requests.columns.quantity"),
              align: "right",
              render: (_, request) =>
                isEditing(request) ? (
                  <InputNumber<number>
                    aria-label={t("services.requests.columns.quantity")}
                    min={1}
                    max={MAX_EQUIPMENT_QUANTITY}
                    precision={0}
                    value={quantities[request.id] ?? request.quantity}
                    // Xóa trống ô thì giữ số cũ
                    onChange={(quantity) =>
                      quantity !== null && setQuantities({ ...quantities, [request.id]: quantity })
                    }
                    style={{ width: 80 }}
                  />
                ) : (
                  request.quantity
                ),
            },
            {
              key: "status",
              title: t("services.requests.columns.status"),
              render: (_, request) => <EquipmentStatusTag status={request.status} />,
            },
            {
              key: "actions",
              title: t("common.actions"),
              align: "right",
              hidden: isReadOnly,
              render: (_, request) =>
                isEditing(request) ? (
                  <Flex gap="small" justify="end">
                    <Button
                      type="primary"
                      size="small"
                      loading={reviewingId === request.id}
                      onClick={() => review(request, true)}
                    >
                      {t("services.requests.approve")}
                    </Button>
                    <Button
                      danger
                      size="small"
                      disabled={reviewingId === request.id}
                      onClick={() => review(request, false)}
                    >
                      {t("services.requests.reject")}
                    </Button>
                  </Flex>
                ) : (
                  <Button type="link" size="small" onClick={() => setReopenedId(request.id)}>
                    {t("services.requests.change")}
                  </Button>
                ),
            },
          ]}
        />
      </Card>

      <Typography.Text type="secondary">{t("services.requests.note")}</Typography.Text>
    </Flex>
  );
}
