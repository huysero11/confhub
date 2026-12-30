// types.ts — kiểu dữ liệu gửi / nhận của API diễn giả tự phản hồi lời mời (UC06), xin thiết bị (UC23) và tự khai
// giờ rảnh (UC07). Giờ rảnh dùng lại kiểu của features/speakers (cùng dạng với khi BTC sửa thay).
import type { EquipmentRequestStatus } from "@/features/services/types";
import type { InvitationStatus } from "@/features/sessions/types";

// ---------- LỜI MỜI CỦA TÔI ----------

// colorIndex: thứ tự tạo của track trong hội nghị (0–4) → màu --track-{colorIndex + 1}.
export type TrackBadge = {
  nameVi: string;
  nameEn: string;
  colorIndex: number;
};

export type CoSpeaker = {
  fullName: string;
  invitationStatus: InvitationStatus;
};

// Vị trí của phiên khi hội nghị đã công bố lịch (BR85). Giờ dạng "09:00".
export type MySessionPlacement = {
  date: string;
  startTime: string;
  endTime: string;
  roomName: string;
};

export type MyInvitation = {
  sessionId: string;
  titleVi: string;
  titleEn: string;
  durationMinutes: number;
  track: TrackBadge | null;
  myStatus: InvitationStatus;
  coSpeakers: CoSpeaker[];
  // null: chưa công bố, lời mời đã từ chối, hoặc bản công bố chưa xếp phiên này.
  placement: MySessionPlacement | null;
};

// Lời mời gom theo hội nghị. canDeclareAvailability: còn ít nhất 1 lời mời chưa từ chối (BR36).
export type MyConferenceInvitations = {
  conferenceId: string;
  nameVi: string;
  nameEn: string;
  venue: string;
  firstDate: string;
  lastDate: string;
  canDeclareAvailability: boolean;
  availabilityDeclared: boolean;
  // Ban tổ chức đã công bố lịch → mỗi phiên có ngày, giờ, phòng.
  isScheduled: boolean;
  sessions: MyInvitation[];
};

// ---------- PHẢN HỒI ----------

export type InvitationResponse = "Accepted" | "Declined";

export type RespondInvitationResult = {
  invitationStatus: InvitationStatus;
  // false → giao diện nhắc khai giờ rảnh sau khi nhận lời (UC06 bước 5).
  availabilityDeclared: boolean;
};

// ---------- THIẾT BỊ CỦA PHIÊN (UC23) ----------

// quantityPerRoom: số phòng nào cũng có sẵn, không cần xin.
export type EquipmentOption = {
  id: string;
  nameVi: string;
  nameEn: string;
  quantityPerRoom: number;
};

export type MyEquipmentRequest = {
  id: string;
  serviceItemId: string;
  quantity: number;
  status: EquipmentRequestStatus;
};

export type SessionEquipment = {
  // false: hội nghị đã kết thúc, chỉ còn xem.
  canEdit: boolean;
  items: EquipmentOption[];
  requests: MyEquipmentRequest[];
};

export type NewEquipmentRequest = {
  serviceItemId: string;
  quantity: number;
};
