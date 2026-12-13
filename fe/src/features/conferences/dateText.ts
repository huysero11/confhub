// dateText.ts — chữ hiển thị ngày theo ngôn ngữ đang chọn.
// Tiếng Việt: 03–04/12/2026; tiếng Anh: Dec 3 – 4, 2026 (theo mockup G3).
import { toAppLanguage } from "@/i18n/i18n";
import { DISPLAY_DATE_FORMAT, parseApiDate } from "./venueTime";

// Mẫu ngày tiếng Anh ngắn: "Dec 3, 2026". Ngày không có giờ → định dạng theo UTC (cùng toUtcDate)
// để múi giờ của máy không làm lệch sang ngày trước / sau.
const englishDateFormat = new Intl.DateTimeFormat("en", {
  month: "short",
  day: "numeric",
  year: "numeric",
  timeZone: "UTC",
});

// ---------- MỘT NGÀY ----------

// "2026-12-03" → "03/12/2026" (vi) hoặc "Dec 3, 2026" (en).
export function formatDate(date: string, language: string): string {
  const value = parseApiDate(date);

  if (toAppLanguage(language) === "vi") {
    return value.format(DISPLAY_DATE_FORMAT);
  }

  return englishDateFormat.format(toUtcDate(date));
}

// "2026-12-03" → "Thứ Năm" (vi) hoặc "Thursday" (en).
export function formatWeekday(date: string, language: string): string {
  const weekdayFormat = new Intl.DateTimeFormat(toAppLanguage(language), {
    weekday: "long",
    timeZone: "UTC",
  });

  return weekdayFormat.format(toUtcDate(date));
}

// "2026-12-03" → "Thứ Năm 03/12" (vi) hoặc "Thursday 12/03" (en): nhãn ngày của lịch, chương trình.
export function formatWeekdayShort(date: string, language: string): string {
  const value = parseApiDate(date);
  const shortDate =
    toAppLanguage(language) === "en" ? value.format("MM/DD") : value.format("DD/MM");

  return `${formatWeekday(date, language)} ${shortDate}`;
}

// ---------- KHOẢNG NGÀY ----------

// Gộp phần trùng của 2 đầu: "03–04/12/2026", "30/11 – 02/12/2026", "30/12/2026 – 02/01/2027".
export function formatDateRange(firstDate: string, lastDate: string, language: string): string {
  if (firstDate === lastDate) {
    return formatDate(firstDate, language);
  }

  const first = parseApiDate(firstDate);
  const last = parseApiDate(lastDate);

  if (toAppLanguage(language) === "en") {
    return englishDateFormat.formatRange(toUtcDate(firstDate), toUtcDate(lastDate));
  }

  if (first.year() !== last.year()) {
    return `${first.format(DISPLAY_DATE_FORMAT)} – ${last.format(DISPLAY_DATE_FORMAT)}`;
  }

  if (first.month() !== last.month()) {
    return `${first.format("DD/MM")} – ${last.format(DISPLAY_DATE_FORMAT)}`;
  }

  return `${first.format("DD")}–${last.format(DISPLAY_DATE_FORMAT)}`;
}

// ---------- ĐỔI SANG Date ----------

// Helper của formatDate, formatWeekday, formatDateRange (cùng file): "2026-12-03" → 00:00 UTC ngày đó.
function toUtcDate(date: string): Date {
  const [year, month, day] = date.split("-");

  return new Date(Date.UTC(Number(year), Number(month) - 1, Number(day)));
}
