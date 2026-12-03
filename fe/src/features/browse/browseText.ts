// browseText.ts — chữ hiển thị dùng chung của trang công khai: hạn đăng ký, ngày tổ chức, giờ.
import { fromVenueIso } from "@/features/conferences/venueTime";

// Hạn đăng ký ngắn trên thẻ: "01/12"; đầy đủ ở trang chi tiết: "17:00 01/12/2026" (giờ nơi tổ chức).
export function formatDeadlineShort(registrationCloseAt: string) {
  return fromVenueIso(registrationCloseAt).format("DD/MM");
}

export function formatDeadline(registrationCloseAt: string) {
  return fromVenueIso(registrationCloseAt).format("HH:mm DD/MM/YYYY");
}

// "08:00:00" (TimeOnly của backend) → "08:00".
export function formatTime(time: string) {
  return time.slice(0, 5);
}
