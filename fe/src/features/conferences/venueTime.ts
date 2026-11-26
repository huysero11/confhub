// venueTime.ts — đổi ngày giờ giữa ô nhập (dayjs) và chuỗi API, theo giờ tại nơi tổ chức.
// Ngày "YYYY-MM-DD" và giờ "HH:mm" của API đã là giờ nơi tổ chức → giữ nguyên chuỗi.
// Riêng hạn đăng ký là một thời điểm: gửi kèm độ lệch +07:00, backend trả về UTC.
import { dayjs, type Dayjs } from "@/lib/dayjs";

export const API_DATE_FORMAT = "YYYY-MM-DD";
export const API_TIME_FORMAT = "HH:mm";
export const DISPLAY_DATE_FORMAT = "DD/MM/YYYY";
export const DISPLAY_DATE_TIME_FORMAT = "DD/MM/YYYY HH:mm";

// Phải khớp Venue:TimeZoneId của backend (Asia/Ho_Chi_Minh). Việt Nam không đổi giờ mùa hè
// nên độ lệch luôn là +07:00.
export const VENUE_UTC_OFFSET = "+07:00";
const VENUE_UTC_OFFSET_MINUTES = 7 * 60;

// ---------- NGÀY VÀ GIỜ TRONG NGÀY ----------

export function parseApiDate(date: string): Dayjs {
  return dayjs(date, API_DATE_FORMAT);
}

export function parseApiTime(time: string): Dayjs {
  return dayjs(time, API_TIME_FORMAT);
}

// "08:30" → 510 (số phút tính từ 00:00), để so sánh và tính độ dài khoảng giờ.
export function toMinutes(time: string): number {
  const [hours, minutes] = time.split(":");

  return Number(hours) * 60 + Number(minutes);
}

// ---------- HẠN ĐĂNG KÝ (THỜI ĐIỂM) ----------

// Ô chọn giờ hiện ngày giờ "như nhìn thấy"; coi đó là giờ nơi tổ chức rồi gắn độ lệch +07:00,
// nên máy BTC đặt múi giờ khác vẫn gửi đúng.
export function toVenueIso(value: Dayjs): string {
  return value.format("YYYY-MM-DDTHH:mm:00") + VENUE_UTC_OFFSET;
}

// Chuỗi UTC của backend ("2026-12-01T16:59:00Z") → dayjs có ngày giờ "như nhìn thấy" bằng giờ
// nơi tổ chức (01/12/2026 23:59), để đưa vào ô chọn giờ.
export function fromVenueIso(value: string): Dayjs {
  const venueTime = dayjs.utc(value).utcOffset(VENUE_UTC_OFFSET_MINUTES);

  return dayjs(venueTime.format("YYYY-MM-DDTHH:mm:ss"));
}

// Bây giờ theo giờ nơi tổ chức (cùng kiểu với fromVenueIso), để kiểm "ở tương lai".
export function venueNow(): Dayjs {
  return fromVenueIso(new Date().toISOString());
}

// Ngày bắt đầu + giờ bắt đầu của ngày → thời điểm bắt đầu (giờ nơi tổ chức).
export function combineDateAndTime(date: Dayjs, time: Dayjs): Dayjs {
  return date.hour(time.hour()).minute(time.minute()).second(0).millisecond(0);
}
