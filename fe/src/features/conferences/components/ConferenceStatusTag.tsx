// ConferenceStatusTag.tsx — nhãn trạng thái hội nghị (Nháp, Đang mở đăng ký...).
// Màu lấy từ màu có sẵn của Tag antd; bo góc mặc định của Tag (đặc tả G3 mục 13).
import { Tag } from "antd";
import { useTranslation } from "react-i18next";
import type { ConferenceStatus } from "../types";

const statusColors: Record<ConferenceStatus, string> = {
  Draft: "default",
  RegistrationOpen: "success",
  RegistrationClosed: "warning",
  Scheduled: "processing",
  Finished: "default",
};

type ConferenceStatusTagProps = {
  status: ConferenceStatus;
};

export function ConferenceStatusTag({ status }: ConferenceStatusTagProps) {
  const { t } = useTranslation();

  return <Tag color={statusColors[status]}>{t(`conference.status.${status}`)}</Tag>;
}
