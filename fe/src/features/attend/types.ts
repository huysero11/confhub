// types.ts — kiểu dữ liệu API đăng ký phía người tham dự (UC12, UC13): đăng ký, đăng ký của tôi, sửa.
import type { PublicMeal } from "@/features/browse/types";
import type { ConferenceStatus } from "@/features/conferences/types";
import type { DietType, RegistrationStatus } from "@/features/registrations/types";

// Tên dị ứng gửi / nhận với API (khớp enum Allergies của backend, trừ None).
export const allergyNames = ["Seafood", "Peanut", "Dairy", "Gluten"] as const;

export type RegisterRequest = {
  ticketTypeId: string;
  dietType: DietType;
  allergies: string[];
  sessionIds: string[];
  // Khung nghỉ có suất tự chọn mà mình lấy (suất gồm trong vé thì khỏi gửi).
  optionalBreakIds: string[];
};

export type RegisterResponse = {
  status: RegistrationStatus;
  // Chỉ khi vào danh sách chờ.
  waitlistPosition: number | null;
};

export type MyTicketType = {
  nameVi: string;
  nameEn: string;
  price: number;
};

export type MyRegistrationListItem = {
  conferenceId: string;
  nameVi: string;
  nameEn: string;
  venue: string;
  firstDate: string;
  lastDate: string;
  conferenceStatus: ConferenceStatus;
  status: RegistrationStatus;
  ticketType: MyTicketType;
  waitlistPosition: number | null;
};

export type MyRegistration = MyRegistrationListItem & {
  dietType: DietType;
  allergies: string[];
  interestSessionIds: string[];
  meals: PublicMeal[];
  // Các suất tự chọn đã chọn.
  selectedBreakIds: string[];
  // Chế độ ăn, suất tự chọn: hội nghị còn nhận đăng ký và đăng ký chưa bị từ chối / hủy (BR54).
  canEdit: boolean;
  // Phiên quan tâm: như canEdit, và mở lại sau khi công bố lịch (BR76).
  canEditInterests: boolean;
  registeredAt: string;
};

export type PreferencesRequest = {
  dietType: DietType;
  allergies: string[];
};

// Các ô của thẻ Suất ăn ở Chi tiết đăng ký: một nút Lưu, hai API (chế độ ăn, suất tự chọn).
export type MealChoices = PreferencesRequest & {
  // Hội nghị không có suất ăn thì form không có ô này.
  optionalBreakIds?: string[];
};

// ---------- LỊCH CỦA TÔI (UC18) ----------

// colorIndex: màu track (null = phiên không có track). conflictsWith: Id các phiên quan tâm trùng giờ (BR84).
export type AgendaItem = {
  sessionId: string;
  titleVi: string;
  titleEn: string;
  colorIndex: number | null;
  startTime: string;
  endTime: string;
  roomName: string;
  speakerNames: string[];
  conflictsWith: string[];
};

export type AgendaDay = {
  date: string;
  items: AgendaItem[];
};

export type AgendaUnscheduledItem = {
  sessionId: string;
  titleVi: string;
  titleEn: string;
  colorIndex: number | null;
  durationMinutes: number;
  speakerNames: string[];
};

export type MyAgenda = {
  isScheduled: boolean;
  registrationStatus: RegistrationStatus;
  conflictPairCount: number;
  canEditInterests: boolean;
  days: AgendaDay[];
  // Chưa công bố: mọi phiên quan tâm; đã công bố: phiên bản công bố chưa xếp.
  unscheduled: AgendaUnscheduledItem[];
};
