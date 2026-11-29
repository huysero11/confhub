// SessionWarnings.tsx — các dòng cảnh báo BR30 dưới tiêu đề phiên (không chặn lưu).
// Backend chỉ trả mã; câu có số (quy mô, sức chứa, thời lượng) ghép ở đây từ dữ liệu sẵn có.
import { Flex, Typography } from "antd";
import { WarningOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import type { TFunction } from "i18next";
import type { SessionListItem } from "../types";

type SessionWarningsProps = {
  session: SessionListItem;
  // Sức chứa phòng lớn nhất; null khi hội nghị chưa có phòng.
  largestCapacity: number | null;
};

export function SessionWarnings({ session, largestCapacity }: SessionWarningsProps) {
  const { t } = useTranslation();

  if (session.warnings.length === 0) {
    return null;
  }

  return (
    <Flex vertical>
      {session.warnings.map((code) => (
        <Typography.Text key={code} type="warning">
          <WarningOutlined /> {getWarningText(t, code, session, largestCapacity)}
        </Typography.Text>
      ))}
    </Flex>
  );
}

// ---------- CÂU CẢNH BÁO ----------

// Helper của SessionWarnings (cùng file): mã → câu đã ghép số; mã lạ → câu chung.
function getWarningText(
  t: TFunction,
  code: string,
  session: SessionListItem,
  largestCapacity: number | null,
) {
  if (code === "NoRoomBigEnough") {
    if (largestCapacity === null) {
      return t("sessions.warnings.NoRoomAtAll");
    }

    return t("sessions.warnings.NoRoomBigEnough", {
      size: session.expectedSize,
      capacity: largestCapacity,
    });
  }

  if (code === "NoSlotLongEnough") {
    return t("sessions.warnings.NoSlotLongEnough", { duration: session.durationMinutes });
  }

  if (code === "NoAcceptedSpeaker") {
    return t("sessions.warnings.NoAcceptedSpeaker");
  }

  return t("sessions.warnings.unknown");
}
