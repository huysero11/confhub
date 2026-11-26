// dayjs.ts — bản dayjs của ứng dụng: bật plugin một lần rồi xuất lại.
// Code cần dayjs import từ file này (không import thẳng "dayjs") để chắc chắn plugin đã bật.
import dayjs from "dayjs";
import customParseFormat from "dayjs/plugin/customParseFormat";
import utc from "dayjs/plugin/utc";

// customParseFormat: đọc chuỗi theo mẫu cho trước (vd "08:30" theo "HH:mm").
// utc: đọc giờ UTC và đổi sang múi giờ có độ lệch cố định (hạn đăng ký).
dayjs.extend(customParseFormat);
dayjs.extend(utc);

export { dayjs };
export type { Dayjs } from "dayjs";
