// types.ts — kiểu dữ liệu gửi / nhận của API quản lý hội nghị, ngày, khung nghỉ.
// Ngày dạng "YYYY-MM-DD", giờ dạng "HH:mm" (giờ nơi tổ chức); hạn đăng ký là chuỗi ISO.

// ---------- HỘI NGHỊ ----------

export type ConferenceStatus =
  "Draft" | "RegistrationOpen" | "RegistrationClosed" | "Scheduled" | "Finished";

export type ConferenceListItem = {
  id: string;
  nameVi: string;
  nameEn: string;
  venue: string;
  status: ConferenceStatus;
  firstDate: string;
  lastDate: string;
  roomCount: number;
  sessionCount: number;
  invitedSpeakerCount: number;
  acceptedSpeakerCount: number;
};

export type ConferenceDetail = {
  id: string;
  nameVi: string;
  nameEn: string;
  descriptionVi: string | null;
  descriptionEn: string | null;
  venue: string;
  registrationCloseAt: string;
  requireApproval: boolean;
  status: ConferenceStatus;
  days: ConferenceDay[];
};

export type ConferenceDetailsRequest = {
  nameVi: string;
  nameEn: string;
  descriptionVi: string | null;
  descriptionEn: string | null;
  venue: string;
  registrationCloseAt: string;
  requireApproval: boolean;
};

export type CreateConferenceRequest = ConferenceDetailsRequest & {
  startDate: string;
  endDate: string;
  dayStartTime: string;
  dayEndTime: string;
};

export type CreatedIdResponse = {
  id: string;
};

// ---------- NGÀY VÀ KHUNG NGHỈ ----------

export type ConferenceDay = {
  id: string;
  date: string;
  startTime: string;
  endTime: string;
  breaks: BreakSlot[];
  // Số khoảng giờ rảnh diễn giả đã khai cho ngày này (báo trước khi xóa ngày — BR25).
  availabilityCount: number;
};

export type BreakSlot = {
  id: string;
  name: string;
  startTime: string;
  endTime: string;
};

export type ConferenceDayRequest = {
  date: string;
  startTime: string;
  endTime: string;
};

export type BreakSlotRequest = {
  name: string;
  startTime: string;
  endTime: string;
};

// ---------- SỐ LIỆU TỔNG QUAN ----------

// Chỉ các trường Tổng quan cần đếm; màn Track / Phiên (T3.6) khai kiểu đầy đủ.
export type TrackSummary = {
  id: string;
};

export type SessionSummary = {
  id: string;
  warnings: string[];
  speakers: SessionSpeakerSummary[];
};

export type SessionSpeakerSummary = {
  speakerId: string;
  invitationStatus: string;
};
