// AvailabilitySummary.tsx — tóm tắt giờ rảnh của một diễn giả trong bảng Diễn giả:
// đã khai → từng ngày một dòng ("N1 09:00–11:00, 13:00–15:00" / Cả ngày / Không tham gia);
// chưa khai → "Coi là rảnh mọi lúc" (BR37); kèm cảnh báo BR40.
import { Flex, Tag, Typography } from "antd";
import { WarningOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import type { TFunction } from "i18next";
import type { Availability, AvailabilityDay } from "../types";

type AvailabilitySummaryProps = {
  availability: Availability;
};

export function AvailabilitySummary({ availability }: AvailabilitySummaryProps) {
  const { t } = useTranslation();

  // Chưa khai
  if (!availability.declared) {
    return (
      <Flex vertical align="flex-start">
        <Tag>{t("availability.notDeclared")}</Tag>
        <Typography.Text type="secondary">{t("availability.alwaysFree")}</Typography.Text>
      </Flex>
    );
  }

  // Đã khai: từng ngày + cảnh báo
  return (
    <Flex vertical align="flex-start">
      <Tag color="success">{t("availability.declared")}</Tag>
      {availability.days.map((day, index) => (
        <Typography.Text key={day.dayId}>
          <Typography.Text type="secondary">
            {t("availability.dayShort", { number: index + 1 })}
          </Typography.Text>{" "}
          {getDayText(t, day)}
        </Typography.Text>
      ))}
      {availability.warnings.map((code) => (
        <Typography.Text key={code} type="warning">
          <WarningOutlined />{" "}
          {t(`availability.warnings.${code}`, { defaultValue: t("availability.warnings.unknown") })}
        </Typography.Text>
      ))}
    </Flex>
  );
}

// ---------- CHỮ CỦA MỘT NGÀY ----------

// Helper của AvailabilitySummary (cùng file): Cả ngày / Không tham gia / "09:00–11:00, 13:00–15:00".
function getDayText(t: TFunction, day: AvailabilityDay) {
  if (day.mode !== "Ranges") {
    return t(`availability.modes.${day.mode}`);
  }

  const rangeTexts = [];
  for (const range of day.ranges) {
    rangeTexts.push(`${range.startTime}–${range.endTime}`);
  }

  return rangeTexts.join(", ");
}
