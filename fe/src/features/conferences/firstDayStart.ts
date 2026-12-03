// firstDayStart.ts — giờ bắt đầu ngày đầu tiên của hội nghị (giờ nơi tổ chức): hạn đăng ký không được
// sau mốc này (BR22). Form thông tin hội nghị và hộp Mở đăng ký cùng dùng.
import type { ConferenceDetail } from "./types";
import { combineDateAndTime, parseApiDate, parseApiTime } from "./venueTime";

// Backend trả các ngày đã sắp theo ngày → ngày đầu tiên là phần tử đầu.
export function getFirstDayStart(conference: ConferenceDetail) {
  const firstDay = conference.days[0];
  if (!firstDay) {
    return null;
  }

  return combineDateAndTime(parseApiDate(firstDay.date), parseApiTime(firstDay.startTime));
}
