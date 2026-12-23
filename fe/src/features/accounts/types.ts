// types.ts — kiểu dữ liệu của API quản lý tài khoản (UC20, phía quản trị viên).
import type { RoleCode } from "@/lib/authSession";

export type AccountStatus = "Unverified" | "PendingApproval" | "Active" | "Locked";

export type AccountListItem = {
  id: string;
  fullName: string;
  email: string;
  role: RoleCode;
  organization: string | null;
  status: AccountStatus;
  createdAt: string;
};

export type AccountPage = {
  items: AccountListItem[];
  page: number;
  pageSize: number;
  total: number;
  // Số tài khoản chờ duyệt, không phụ thuộc bộ lọc.
  pendingCount: number;
};

// Tab của màn Tài khoản: một trạng thái hoặc "All" (Tất cả, gồm cả chưa xác thực email).
export type AccountTab = "PendingApproval" | "Active" | "Locked" | "All";

export type AccountFilters = {
  status: AccountTab;
  role: RoleCode | null;
  q: string;
  page: number;
};

// Chỉ hai vai trò không tự đăng ký được (BR88).
export type CreateAccountRequest = {
  role: "Staff" | "Admin";
  fullName: string;
  email: string;
};
