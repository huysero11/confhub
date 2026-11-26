// useConferenceFormRules.ts — hook quy tắc nhập liệu của các form hội nghị, ngày, khung nghỉ.
// Trùng quy tắc backend (BR17, BR18, BR20–BR23) để báo lỗi ngay dưới ô, trước khi gửi.
// Chữ lỗi theo ngôn ngữ hiện tại (qua t).
import type { Rule } from "antd/es/form";
import { useTranslation } from "react-i18next";
import type { Dayjs } from "@/lib/dayjs";
import type { BreakSlot, ConferenceDay } from "../types";
import { API_TIME_FORMAT, toMinutes, venueNow } from "../venueTime";

// Giá trị của DatePicker.RangePicker / TimePicker.RangePicker: [đầu, cuối].
export type DayjsRange = [Dayjs, Dayjs];

const MAX_DAYS = 14;
const MIN_DAY_MINUTES = 60;

export function useConferenceFormRules() {
  const { t } = useTranslation();

  // ---------- BẮT BUỘC VÀ ĐỘ DÀI ----------

  const requiredRule: Rule = {
    required: true,
    whitespace: true,
    message: t("validation.NotEmptyValidator"),
  };

  function maxLengthRule(max: number): Rule {
    return {
      max,
      transform: (text: string | undefined) => text?.trim(),
      message: t("validation.maxLength", { max }),
    };
  }

  // Tên hội nghị, địa điểm, tên khung nghỉ: bắt buộc + tối đa max ký tự.
  function requiredTextRules(max: number): Rule[] {
    return [requiredRule, maxLengthRule(max)];
  }

  // Mô tả tùy chọn, nhưng bản kia có nội dung thì bản này cũng phải có (BR17).
  function descriptionRules(otherLanguageField: string): Rule[] {
    return [
      maxLengthRule(4000),
      ({ getFieldValue }) => ({
        validator: (_, text: string | undefined) => {
          const otherText = getFieldValue(otherLanguageField) as string | undefined;

          if (isBlank(text) && !isBlank(otherText)) {
            return Promise.reject(new Error(t("validation.TranslationRequired")));
          }

          return Promise.resolve();
        },
      }),
    ];
  }

  // ---------- NGÀY TỔ CHỨC ----------

  // Khoảng ngày khi tạo hội nghị: không ở quá khứ, tối đa 14 ngày (BR21).
  const dateRangeRules: Rule[] = [
    { required: true, message: t("validation.NotEmptyValidator") },
    {
      validator: (_, dates: DayjsRange | undefined) => {
        if (!dates) {
          return Promise.resolve();
        }

        if (dates[0].isBefore(venueNow(), "day")) {
          return Promise.reject(new Error(t("errors.DayInPast")));
        }

        if (dates[1].diff(dates[0], "day") + 1 > MAX_DAYS) {
          return Promise.reject(new Error(t("errors.TooManyDays")));
        }

        return Promise.resolve();
      },
    },
  ];

  // Một ngày (thêm / sửa ngày): không ở quá khứ.
  const dayDateRules: Rule[] = [
    { required: true, message: t("validation.NotEmptyValidator") },
    {
      validator: (_, date: Dayjs | undefined) => {
        if (date && date.isBefore(venueNow(), "day")) {
          return Promise.reject(new Error(t("errors.DayInPast")));
        }

        return Promise.resolve();
      },
    },
  ];

  // Giờ của ngày: bước 15 phút, kết thúc sau bắt đầu, dài ít nhất 60 phút (BR18, BR21).
  const dayHoursRules: Rule[] = [
    { required: true, message: t("validation.NotEmptyValidator") },
    {
      validator: (_, hours: DayjsRange | undefined) => {
        const message = getTimeRangeError(hours, MIN_DAY_MINUTES);

        return message ? Promise.reject(new Error(t(message))) : Promise.resolve();
      },
    },
  ];

  // ---------- HẠN ĐĂNG KÝ ----------

  // Ở tương lai và không sau giờ bắt đầu ngày đầu tiên (BR22).
  // getFirstDayStart: lúc tạo lấy từ ô ngày + giờ; lúc sửa lấy từ ngày đầu của hội nghị.
  function registrationCloseRules(getFirstDayStart: () => Dayjs | null): Rule[] {
    return [
      { required: true, message: t("validation.NotEmptyValidator") },
      {
        validator: (_, closeAt: Dayjs | undefined) => {
          if (!closeAt) {
            return Promise.resolve();
          }

          if (!closeAt.isAfter(venueNow())) {
            return Promise.reject(new Error(t("errors.RegistrationCloseInPast")));
          }

          const firstDayStart = getFirstDayStart();
          if (firstDayStart && closeAt.isAfter(firstDayStart)) {
            return Promise.reject(new Error(t("errors.RegistrationCloseAfterStart")));
          }

          return Promise.resolve();
        },
      },
    ];
  }

  // ---------- KHUNG NGHỈ ----------

  // Nằm trong giờ của ngày, không chồng khung khác cùng ngày (chạm đầu mút được — BR23).
  // editingBreakId: khung đang sửa, bỏ qua khi so chồng với chính nó.
  function breakHoursRules(day: ConferenceDay, editingBreakId: string | undefined): Rule[] {
    return [
      { required: true, message: t("validation.NotEmptyValidator") },
      {
        validator: (_, hours: DayjsRange | undefined) => {
          const message = getTimeRangeError(hours, 0);
          if (message) {
            return Promise.reject(new Error(t(message)));
          }

          if (!hours) {
            return Promise.resolve();
          }

          const start = toMinutes(hours[0].format(API_TIME_FORMAT));
          const end = toMinutes(hours[1].format(API_TIME_FORMAT));

          if (start < toMinutes(day.startTime) || end > toMinutes(day.endTime)) {
            return Promise.reject(new Error(t("errors.BreakOutsideDay")));
          }

          const overlappingBreak = findOverlappingBreak(day.breaks, start, end, editingBreakId);
          if (overlappingBreak) {
            return Promise.reject(
              new Error(
                t("days.breakOverlapWith", {
                  name: overlappingBreak.name,
                  startTime: overlappingBreak.startTime,
                  endTime: overlappingBreak.endTime,
                }),
              ),
            );
          }

          return Promise.resolve();
        },
      },
    ];
  }

  return {
    requiredTextRules,
    descriptionRules,
    dateRangeRules,
    dayDateRules,
    dayHoursRules,
    registrationCloseRules,
    breakHoursRules,
  };
}

// ---------- HÀM KIỂM TRA DÙNG CHUNG ----------

// Helper của descriptionRules (cùng file): chuỗi rỗng / toàn khoảng trắng coi như không nhập.
function isBlank(text: string | undefined | null) {
  return !text || text.trim().length === 0;
}

// Helper của dayHoursRules, breakHoursRules (cùng file): trả khóa chữ lỗi, hợp lệ thì null.
// minMinutes: độ dài tối thiểu (ngày 60 phút; khung nghỉ 0 vì bước 15 phút đã đủ ≥ 15 phút).
function getTimeRangeError(hours: DayjsRange | undefined, minMinutes: number) {
  if (!hours) {
    return null;
  }

  const start = toMinutes(hours[0].format(API_TIME_FORMAT));
  const end = toMinutes(hours[1].format(API_TIME_FORMAT));

  if (start % 15 !== 0 || end % 15 !== 0) {
    return "validation.QuarterHourStep";
  }

  if (end <= start) {
    return "validation.EndNotAfterStart";
  }

  if (end - start < minMinutes) {
    return "validation.DayTooShort";
  }

  return null;
}

// Helper của breakHoursRules (cùng file): khung nghỉ đầu tiên chồng [start, end), không có thì null.
function findOverlappingBreak(
  breaks: BreakSlot[],
  start: number,
  end: number,
  editingBreakId: string | undefined,
) {
  for (const breakSlot of breaks) {
    if (breakSlot.id === editingBreakId) {
      continue;
    }

    const overlaps = start < toMinutes(breakSlot.endTime) && toMinutes(breakSlot.startTime) < end;
    if (overlaps) {
      return breakSlot;
    }
  }

  return null;
}
