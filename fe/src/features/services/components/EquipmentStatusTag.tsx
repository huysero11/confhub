// EquipmentStatusTag.tsx — nhãn trạng thái yêu cầu thiết bị: chờ duyệt vàng, đã duyệt xanh lá, bị từ chối đỏ.
import { Tag } from "antd";
import { useTranslation } from "react-i18next";
import type { EquipmentRequestStatus } from "../types";

const statusColors: Record<EquipmentRequestStatus, string> = {
  Pending: "warning",
  Approved: "success",
  Rejected: "error",
};

type EquipmentStatusTagProps = {
  status: EquipmentRequestStatus;
};

export function EquipmentStatusTag({ status }: EquipmentStatusTagProps) {
  const { t } = useTranslation();

  return <Tag color={statusColors[status]}>{t(`services.requests.status.${status}`)}</Tag>;
}
