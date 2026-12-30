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
  // Việc chờ ban tổ chức xử lý.
  pendingRegistrationCount: number;
  pendingEquipmentRequestCount: number;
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

// ---------- MỞ / ĐÓNG ĐĂNG KÝ ----------

// Một API cho mở, gia hạn và mở lại (BR45, BR46).
export type OpenRegistrationRequest = {
  registrationCloseAt: string;
};

export type RegistrationStateResponse = {
  status: ConferenceStatus;
  registrationCloseAt: string;
};

// ---------- NGÀY VÀ KHUNG NGHỈ ----------

export type ConferenceDay = {
  id: string;
  date: string;
  startTime: string;
  endTime: string;
  breaks: ManagedBreakSlot[];
  // Số khoảng giờ rảnh diễn giả đã khai cho ngày này (báo trước khi xóa ngày — BR25).
  availabilityCount: number;
  // Số phiên của lịch đang công bố trong ngày này (cũng báo trước khi xóa ngày — BR78).
  publishedSessionCount: number;
};

export type BreakSlot = {
  id: string;
  name: string;
  startTime: string;
  endTime: string;
};

// Khung nghỉ ở trang quản lý: kèm suất đang phục vụ (UC24). voucherCount: số phiếu ăn của khung, báo trước khi
// gỡ suất hoặc xóa khung (BR94).
export type ManagedBreakSlot = BreakSlot & {
  serviceItemId: string | null;
  isServiceOptional: boolean;
  voucherCount: number;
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
