// useAvailabilityRules.ts — hook quy tắc khai giờ rảnh (BR38): mỗi khoảng nằm trong giờ của ngày,
// bước 15 phút, bắt đầu trước kết thúc, không chồng khoảng khác cùng ngày; "Một số khung giờ" phải
// có ít nhất 1 khoảng. Chữ lỗi theo ngôn ngữ hiện tại.
import type { FormListProps, Rule } from "antd/es/form";
import { useTranslation } from "react-i18next";
import type { DayjsRange } from "@/features/conferences/hooks/useConferenceFormRules";
import { API_TIME_FORMAT, toMinutes } from "@/features/conferences/venueTime";
import type { AvailabilityDay } from "../types";

export function useAvailabilityRules() {
  const { t } = useTranslation();

  // ---------- MỘT KHOẢNG ----------

  // dayIndex, rangeIndex: vị trí của khoảng trong form (days[dayIndex].ranges[rangeIndex]).
  function rangeRules(day: AvailabilityDay, dayIndex: number, rangeIndex: number): Rule[] {
    return [
      { required: true, message: t("validation.NotEmptyValidator") },
      ({ getFieldValue }) => ({
        validator: (_, range: DayjsRange | undefined) => {
          if (!range) {
            return Promise.resolve();
          }

          const start = toMinutes(range[0].format(API_TIME_FORMAT));
          const end = toMinutes(range[1].format(API_TIME_FORMAT));

          if (start % 15 !== 0 || end % 15 !== 0) {
            return Promise.reject(new Error(t("validation.QuarterHourStep")));
          }

          if (end <= start) {
            return Promise.reject(new Error(t("validation.EndNotAfterStart")));
          }

          if (start < toMinutes(day.dayStartTime) || end > toMinutes(day.dayEndTime)) {
            return Promise.reject(
              new Error(
                t("availability.rangeOutsideDay", {
                  startTime: day.dayStartTime,
                  endTime: day.dayEndTime,
                }),
              ),
            );
          }

          // So với các khoảng khác cùng ngày (chạm đầu mút được)
          const dayRanges = (getFieldValue(["days", dayIndex, "ranges"]) ?? []) as (
            DayjsRange | undefined
          )[];
          const overlappingRange = findOverlappingRange(dayRanges, rangeIndex, start, end);
          if (overlappingRange) {
            return Promise.reject(
              new Error(
                t("availability.rangeOverlap", {
                  range: formatRange(range),
                  other: formatRange(overlappingRange),
                }),
              ),
            );
          }

          return Promise.resolve();
        },
      }),
    ];
  }

  // ---------- CẢ DANH SÁCH KHOẢNG CỦA MỘT NGÀY ----------

  // Gắn vào Form.List của ngày; danh sách chỉ được vẽ khi ngày chọn "Một số khung giờ".
  const rangesListRules: NonNullable<FormListProps["rules"]> = [
    {
      validator: (_, ranges: unknown[] | undefined) => {
        if (!ranges || ranges.length === 0) {
          return Promise.reject(new Error(t("availability.rangesRequired")));
        }

        return Promise.resolve();
      },
    },
  ];

  return { rangeRules, rangesListRules };
}

// ---------- HÀM KIỂM TRA DÙNG CHUNG ----------

// Helper của rangeRules (cùng file): khoảng đầu tiên (khác chính nó) chồng [start, end), không có → null.
function findOverlappingRange(
  dayRanges: (DayjsRange | undefined)[],
  rangeIndex: number,
  start: number,
  end: number,
) {
  for (let index = 0; index < dayRanges.length; index++) {
    const otherRange = dayRanges[index];
    if (index === rangeIndex || !otherRange) {
      continue;
    }

    const otherStart = toMinutes(otherRange[0].format(API_TIME_FORMAT));
    const otherEnd = toMinutes(otherRange[1].format(API_TIME_FORMAT));
    if (start < otherEnd && otherStart < end) {
      return otherRange;
    }
  }

  return null;
}

// Helper của rangeRules (cùng file): [09:00, 11:00] → "09:00–11:00".
function formatRange(range: DayjsRange) {
  return `${range[0].format(API_TIME_FORMAT)}–${range[1].format(API_TIME_FORMAT)}`;
}
