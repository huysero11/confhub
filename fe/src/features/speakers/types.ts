// types.ts — kiểu dữ liệu của lời mời diễn giả, bảng diễn giả và giờ rảnh (UC05, UC07).
// Giờ "HH:mm", ngày "YYYY-MM-DD" theo giờ nơi tổ chức (như hội nghị).
import type { BreakSlot } from "@/features/conferences/types";
import type { InvitationStatus } from "@/features/sessions/types";

// ---------- GIỜ RẢNH ----------

// AllDay: cả ngày · Unavailable: không tham gia · Ranges: một số khung giờ (BR37).
export type AvailabilityMode = "AllDay" | "Unavailable" | "Ranges";

export type TimeRange = {
  startTime: string;
  endTime: string;
};

export type AvailabilityDay = {
  dayId: string;
  date: string;
  dayStartTime: string;
  dayEndTime: string;
  breaks: BreakSlot[];
  mode: AvailabilityMode;
  ranges: TimeRange[];
};

export type Availability = {
  // false: chưa khai dòng nào → coi là rảnh mọi lúc (mọi ngày trả về AllDay).
  declared: boolean;
  days: AvailabilityDay[];
  // Mã cảnh báo BR40: NoRangeLongEnough.
  warnings: string[];
};

export type DayAvailabilityRequest = {
  dayId: string;
  mode: AvailabilityMode;
  ranges: TimeRange[];
};

// Gửi đủ mọi ngày của hội nghị (backend kiểm DaysMismatch), thay cả bộ (BR39).
export type AvailabilityRequest = {
  days: DayAvailabilityRequest[];
};

// ---------- BẢNG DIỄN GIẢ ----------

export type SpeakerSession = {
  sessionId: string;
  titleVi: string;
  titleEn: string;
  invitationStatus: InvitationStatus;
};

export type ConferenceSpeaker = {
  speakerId: string;
  fullName: string;
  email: string;
  organization: string | null;
  sessions: SpeakerSession[];
  availability: Availability;
};
