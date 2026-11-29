// types.ts — kiểu dữ liệu gửi / nhận của API diễn giả tự phản hồi lời mời (UC06) và tự khai giờ
// rảnh (UC07). Giờ rảnh dùng lại kiểu của features/speakers (cùng dạng với khi BTC sửa thay).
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

export type MyInvitation = {
  sessionId: string;
  titleVi: string;
  titleEn: string;
  durationMinutes: number;
  track: TrackBadge | null;
  myStatus: InvitationStatus;
  coSpeakers: CoSpeaker[];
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
  sessions: MyInvitation[];
};

// ---------- PHẢN HỒI ----------

export type InvitationResponse = "Accepted" | "Declined";

export type RespondInvitationResult = {
  invitationStatus: InvitationStatus;
  // false → giao diện nhắc khai giờ rảnh sau khi nhận lời (UC06 bước 5).
  availabilityDeclared: boolean;
};
