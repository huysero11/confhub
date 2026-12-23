// api.ts — gọi API quản lý tài khoản (quyền Account.Manage).
import { apiClient } from "@/lib/apiClient";
import type { AccountFilters, AccountPage, CreateAccountRequest } from "./types";

const accountsPath = "/admin/accounts";

// Chỉ gửi bộ lọc đang dùng; tab "Tất cả" = không gửi status.
export async function getAccounts(filters: AccountFilters) {
  const params: Record<string, string | number> = { page: filters.page };
  if (filters.status !== "All") {
    params.status = filters.status;
  }
  if (filters.role) {
    params.role = filters.role;
  }
  if (filters.q) {
    params.q = filters.q;
  }

  const response = await apiClient.get<AccountPage>(accountsPath, { params });

  return response.data;
}

export async function createAccount(request: CreateAccountRequest) {
  await apiClient.post(accountsPath, request);
}

export async function approveAccount(userId: string) {
  await apiClient.post(`${accountsPath}/${userId}/approve`);
}

export async function rejectAccount(userId: string, reason: string) {
  await apiClient.post(`${accountsPath}/${userId}/reject`, { reason });
}

export async function lockAccount(userId: string) {
  await apiClient.post(`${accountsPath}/${userId}/lock`);
}

export async function unlockAccount(userId: string) {
  await apiClient.post(`${accountsPath}/${userId}/unlock`);
}
