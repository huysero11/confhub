// queryKeys.ts — khóa cache danh sách đăng ký; mỗi bộ lọc một khóa, cùng nằm dưới khóa của hội nghị
// để invalidate ["conferences", conferenceId] làm mới mọi trang / tab.
import type { RegistrationFilters } from "./types";

export const registrationKeys = {
  page: (conferenceId: string, filters: RegistrationFilters) =>
    ["conferences", conferenceId, "registrations", filters] as const,
};

// Tab mặc định "Chờ duyệt", trang 1 — Badge ở sidebar và thẻ ở Tổng quan dùng chung bộ lọc này
// với màn Đăng ký để chỉ tải một lần.
export const defaultRegistrationFilters: RegistrationFilters = {
  status: "Pending",
  ticketTypeId: null,
  q: "",
  page: 1,
};
