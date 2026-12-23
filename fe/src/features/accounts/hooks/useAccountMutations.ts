// useAccountMutations.ts — hook duyệt, từ chối, khóa, mở khóa, tạo tài khoản.
// Xong thì làm mới mọi danh sách tài khoản và Badge. Dùng onSettled (cả khi lỗi): lỗi thường gặp nhất là
// quản trị viên khác vừa đổi trạng thái, lúc đó bảng đang hiện dữ liệu cũ.
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { approveAccount, createAccount, lockAccount, rejectAccount, unlockAccount } from "../api";
import { accountKeys } from "../queryKeys";
import type { CreateAccountRequest } from "../types";

export function useCreateAccount() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: CreateAccountRequest) => createAccount(request),
    onSettled: () => queryClient.invalidateQueries({ queryKey: accountKeys.all }),
  });
}

export function useApproveAccount() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (userId: string) => approveAccount(userId),
    onSettled: () => queryClient.invalidateQueries({ queryKey: accountKeys.all }),
  });
}

export function useRejectAccount() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ userId, reason }: { userId: string; reason: string }) =>
      rejectAccount(userId, reason),
    onSettled: () => queryClient.invalidateQueries({ queryKey: accountKeys.all }),
  });
}

export function useLockAccount() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (userId: string) => lockAccount(userId),
    onSettled: () => queryClient.invalidateQueries({ queryKey: accountKeys.all }),
  });
}

export function useUnlockAccount() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (userId: string) => unlockAccount(userId),
    onSettled: () => queryClient.invalidateQueries({ queryKey: accountKeys.all }),
  });
}
