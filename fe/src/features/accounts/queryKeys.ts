// queryKeys.ts — khóa cache danh sách tài khoản; mỗi bộ lọc một khóa, cùng nằm dưới ["accounts"]
// để một lần invalidate làm mới mọi trang / tab và Badge ở sidebar.
import type { AccountFilters } from "./types";

export const accountKeys = {
  all: ["accounts"] as const,
  page: (filters: AccountFilters) => [...accountKeys.all, filters] as const,
};

// Tab mặc định "Chờ duyệt", trang 1 — Badge ở sidebar dùng chung bộ lọc này với màn Tài khoản
// để chỉ tải một lần.
export const defaultAccountFilters: AccountFilters = {
  status: "PendingApproval",
  role: null,
  q: "",
  page: 1,
};
