// InvitationStatusTag.tsx — nhãn trạng thái lời mời: Chờ phản hồi / Đã nhận lời / Đã từ chối.
import { Tag } from "antd";
import { useTranslation } from "react-i18next";
import type { InvitationStatus } from "@/features/sessions/types";

const statusColors: Record<InvitationStatus, string> = {
  Pending: "warning",
  Accepted: "success",
  Declined: "error",
};

type InvitationStatusTagProps = {
  status: InvitationStatus;
};

export function InvitationStatusTag({ status }: InvitationStatusTagProps) {
  const { t } = useTranslation();

  return <Tag color={statusColors[status]}>{t(`speakers.status.${status}`)}</Tag>;
}
