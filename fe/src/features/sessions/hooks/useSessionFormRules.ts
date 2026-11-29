// useSessionFormRules.ts — hook quy tắc riêng của form phiên: thời lượng, quy mô dự kiến (BR18, BR29).
// Tiêu đề / tóm tắt dùng chung quy tắc độ dài, song ngữ của useConferenceFormRules.
import type { Rule } from "antd/es/form";
import { useTranslation } from "react-i18next";
import { MAX_DURATION_MINUTES, MAX_EXPECTED_SIZE, MIN_DURATION_MINUTES } from "../sessionLimits";

export function useSessionFormRules() {
  const { t } = useTranslation();

  // Thời lượng 15–240 phút, bội số của 15 (khớp tập mốc thời gian của thuật toán).
  const durationRules: Rule[] = [
    { required: true, message: t("validation.NotEmptyValidator") },
    {
      validator: (_, minutes: number | null | undefined) => {
        if (minutes === null || minutes === undefined) {
          return Promise.resolve();
        }

        if (minutes < MIN_DURATION_MINUTES || minutes > MAX_DURATION_MINUTES) {
          return Promise.reject(new Error(t("validation.DurationRange")));
        }

        if (minutes % 15 !== 0) {
          return Promise.reject(new Error(t("validation.DurationStep")));
        }

        return Promise.resolve();
      },
    },
  ];

  // Quy mô tùy chọn (trống → tự ước lượng), có thì 1–10 000.
  const expectedSizeRules: Rule[] = [
    {
      type: "integer",
      min: 1,
      max: MAX_EXPECTED_SIZE,
      message: t("validation.ExpectedSizeRange"),
    },
  ];

  return { durationRules, expectedSizeRules };
}
