// types.ts — kiểu dữ liệu của API công khai: danh sách, chi tiết, chương trình, chi tiết phiên (UC10, UC11).
// Chi tiết và chương trình có phần "của tôi" khi gửi kèm token (null nếu khách / chưa đăng ký).
import type { BreakSlot, ConferenceStatus } from "@/features/conferences/types";
import type { RegistrationStatus } from "@/features/registrations/types";

// ---------- DANH SÁCH ----------

export type PublicConferenceFilter = "upcoming" | "open" | "past";

export type PublicConferenceListItem = {
  id: string;
  nameVi: string;
  nameEn: string;
  venue: string;
  firstDate: string;
  lastDate: string;
  status: ConferenceStatus;
  registrationCloseAt: string;
  sessionCount: number;
  // Giá thấp nhất; null khi chưa có loại vé.
  minPrice: number | null;
};

export type PublicConferencePage = {
  items: PublicConferenceListItem[];
  page: number;
  pageSize: number;
  total: number;
};

export type BrowseFilters = {
  q: string;
  filter: PublicConferenceFilter;
  page: number;
};

// ---------- CHI TIẾT ----------

export type PublicConferenceDay = {
  date: string;
  // "08:00:00"
  startTime: string;
  endTime: string;
};

export type PublicTicketType = {
  id: string;
  nameVi: string;
  nameEn: string;
  price: number;
  remaining: number;
  waitlistCount: number;
};

export type PublicMyRegistration = {
  status: RegistrationStatus;
  waitlistPosition: number | null;
};

// Một suất ăn phục vụ trong khung nghỉ (không có giá: đó là tiền ban tổ chức trả nhà cung cấp).
export type PublicMeal = {
  breakId: string;
  date: string;
  breakName: string;
  // "11:30:00"
  startTime: string;
  endTime: string;
  nameVi: string;
  nameEn: string;
  // true: người tham dự tự chọn; false: gồm trong vé.
  isServiceOptional: boolean;
};

export type PublicConferenceDetail = {
  id: string;
  nameVi: string;
  nameEn: string;
  descriptionVi: string | null;
  descriptionEn: string | null;
  venue: string;
  status: ConferenceStatus;
  registrationCloseAt: string;
  requireApproval: boolean;
  days: PublicConferenceDay[];
  ticketTypes: PublicTicketType[];
  meals: PublicMeal[];
  myRegistration: PublicMyRegistration | null;
};

// ---------- CHƯƠNG TRÌNH ----------

export type ProgramTrack = {
  id: string;
  nameVi: string;
  nameEn: string;
  // Thứ tự tạo (0–4) → màu track.
  colorIndex: number;
};

export type ProgramSpeaker = {
  fullName: string;
  organization: string | null;
};

// Vị trí theo bản lịch đã công bố (BR77). Giờ dạng "09:00".
export type ProgramPlacement = {
  dayId: string;
  startTime: string;
  endTime: string;
  roomName: string;
};

export type ProgramDay = {
  id: string;
  date: string;
  startTime: string;
  endTime: string;
  breaks: BreakSlot[];
};

export type ProgramSession = {
  id: string;
  titleVi: string;
  titleEn: string;
  trackId: string | null;
  durationMinutes: number;
  speakers: ProgramSpeaker[];
  // null: chưa công bố, hoặc bản công bố chưa xếp phiên này ("Đang cập nhật giờ").
  placement: ProgramPlacement | null;
};

export type Program = {
  // true: ban tổ chức đã công bố lịch → có giờ, phòng.
  isScheduled: boolean;
  tracks: ProgramTrack[];
  days: ProgramDay[];
  sessions: ProgramSession[];
  // null: khách / chưa đăng ký / bị từ chối → không hiện sao.
  myInterestSessionIds: string[] | null;
  canEditInterests: boolean;
};

// ---------- CHI TIẾT PHIÊN ----------

export type PublicSessionSpeaker = {
  fullName: string;
  organization: string | null;
  bio: string | null;
};

export type PublicSession = {
  id: string;
  titleVi: string;
  titleEn: string;
  abstractVi: string | null;
  abstractEn: string | null;
  track: { nameVi: string; nameEn: string; colorIndex: number } | null;
  durationMinutes: number;
  speakers: PublicSessionSpeaker[];
};
