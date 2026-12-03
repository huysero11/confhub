// types.ts — kiểu dữ liệu gửi / nhận của API track và phiên (UC08).
// Lời mời diễn giả nằm trong phiên nên trạng thái lời mời cũng khai ở đây.

// ---------- TRACK ----------

export type Track = {
  id: string;
  nameVi: string;
  nameEn: string;
};

export type TrackRequest = {
  nameVi: string;
  nameEn: string;
};

// ---------- PHIÊN ----------

export type InvitationStatus = "Pending" | "Accepted" | "Declined";

export type SessionSpeaker = {
  speakerId: string;
  fullName: string;
  invitationStatus: InvitationStatus;
};

export type SessionListItem = {
  id: string;
  titleVi: string;
  titleEn: string;
  trackId: string | null;
  durationMinutes: number;
  // null: để thuật toán tự ước lượng từ số người quan tâm.
  expectedSize: number | null;
  speakers: SessionSpeaker[];
  // Mã cảnh báo BR30: NoRoomBigEnough, NoSlotLongEnough, NoAcceptedSpeaker.
  warnings: string[];
  // Số người tham dự đã đánh dấu quan tâm phiên (G4).
  interestCount: number;
};

export type SessionSpeakerDetail = SessionSpeaker & {
  email: string;
  organization: string | null;
};

export type SessionDetail = {
  id: string;
  titleVi: string;
  titleEn: string;
  abstractVi: string | null;
  abstractEn: string | null;
  trackId: string | null;
  durationMinutes: number;
  expectedSize: number | null;
  speakers: SessionSpeakerDetail[];
  interestCount: number;
};

export type SessionRequest = {
  titleVi: string;
  titleEn: string;
  abstractVi: string | null;
  abstractEn: string | null;
  trackId: string | null;
  durationMinutes: number;
  expectedSize: number | null;
};
