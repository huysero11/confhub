// AccountStatusTag.tsx — nhãn trạng thái tài khoản: đang hoạt động xanh lá, chờ duyệt vàng, đã khóa đỏ,
// chưa xác thực email xám.
import { Tag } from "antd";
import { useTranslation } from "react-i18next";
import type { AccountStatus } from "../types";

const statusColors: Record<AccountStatus, string> = {
  Unverified: "default",
  PendingApproval: "warning",
  Active: "success",
  Locked: "error",
};

type AccountStatusTagProps = {
  status: AccountStatus;
};

export function AccountStatusTag({ status }: AccountStatusTagProps) {
  const { t } = useTranslation();

  return <Tag color={statusColors[status]}>{t(`accounts.status.${status}`)}</Tag>;
}
