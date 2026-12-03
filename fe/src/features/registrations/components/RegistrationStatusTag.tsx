// RegistrationStatusTag.tsx — nhãn trạng thái đăng ký (đặc tả G4 mục 13): đã duyệt xanh lá, chờ duyệt vàng,
// danh sách chờ màu chính, bị từ chối đỏ, đã hủy xám.
import { Tag, theme } from "antd";
import { useTranslation } from "react-i18next";
import type { RegistrationStatus } from "../types";

const statusColors: Record<RegistrationStatus, string> = {
  Approved: "success",
  Pending: "warning",
  Waitlisted: "",
  Rejected: "error",
  Cancelled: "default",
};

type RegistrationStatusTagProps = {
  status: RegistrationStatus;
  waitlistPosition?: number | null;
};

export function RegistrationStatusTag({ status, waitlistPosition }: RegistrationStatusTagProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();

  // Danh sách chờ: Tag không có sẵn màu chính → chữ và viền màu chính của theme (đổi theo sáng / tối)
  if (status === "Waitlisted") {
    return (
      <Tag
        style={{
          color: token.colorPrimary,
          background: "transparent",
          borderColor: token.colorPrimary,
        }}
      >
        {waitlistPosition
          ? t("registrations.waitlistPosition", { position: waitlistPosition })
          : t("registrations.status.Waitlisted")}
      </Tag>
    );
  }

  return <Tag color={statusColors[status]}>{t(`registrations.status.${status}`)}</Tag>;
}
