// types.ts — kiểu dữ liệu API đăng ký phía người tham dự (UC12, UC13): đăng ký, đăng ký của tôi, sửa.
import type { ConferenceStatus } from "@/features/conferences/types";
import type { DietType, RegistrationStatus } from "@/features/registrations/types";

// Tên dị ứng gửi / nhận với API (khớp enum Allergies của backend, trừ None).
export const allergyNames = ["Seafood", "Peanut", "Dairy", "Gluten"] as const;

export type RegisterRequest = {
  ticketTypeId: string;
  dietType: DietType;
  allergies: string[];
  sessionIds: string[];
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
  // Hội nghị còn nhận đăng ký và đăng ký chưa bị từ chối / hủy (BR55).
  canEdit: boolean;
  registeredAt: string;
};

export type PreferencesRequest = {
  dietType: DietType;
  allergies: string[];
};
