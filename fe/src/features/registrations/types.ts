// types.ts — kiểu dữ liệu của API duyệt đăng ký tham dự (UC14, phía ban tổ chức).

export type RegistrationStatus = "Pending" | "Approved" | "Waitlisted" | "Rejected" | "Cancelled";

export type DietType = "Regular" | "Vegetarian";

export type RegistrationListItem = {
  id: string;
  fullName: string;
  email: string;
  organization: string | null;
  ticketTypeId: string;
  status: RegistrationStatus;
  dietType: DietType;
  // Tên dị ứng: "Seafood", "Peanut", "Dairy", "Gluten".
  allergies: string[];
  interestCount: number;
  createdAt: string;
  // Chỉ đăng ký đang chờ mới có (1 = được xếp chỗ trước nhất trong loại vé).
  waitlistPosition: number | null;
};

export type RegistrationCounts = {
  pending: number;
  approved: number;
  waitlisted: number;
  rejected: number;
};

// Suất ăn của người đang giữ chỗ (chờ duyệt + đã duyệt).
export type MealSummary = {
  regular: number;
  vegetarian: number;
  seafood: number;
  peanut: number;
  dairy: number;
  gluten: number;
};

export type RegistrationPage = {
  items: RegistrationListItem[];
  page: number;
  pageSize: number;
  total: number;
  counts: RegistrationCounts;
  meals: MealSummary;
};

// Tab của màn Đăng ký: một trạng thái hoặc "All" (Tất cả).
export type RegistrationTab = "Pending" | "Approved" | "Waitlisted" | "Rejected" | "All";

export type RegistrationFilters = {
  status: RegistrationTab;
  ticketTypeId: string | null;
  q: string;
  page: number;
};

export type RegistrationBatchResponse = {
  changedCount: number;
  skippedCount: number;
  promotedCount: number;
};
