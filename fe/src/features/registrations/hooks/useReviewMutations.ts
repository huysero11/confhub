// useReviewMutations.ts — hook duyệt / từ chối nhiều đăng ký.
// Xong thì làm mới dữ liệu của hội nghị: bảng, số đếm, Badge, loại vé (đã giữ / đang chờ), Tổng quan.
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { conferenceKeys } from "@/features/conferences/queryKeys";
import { approveRegistrations, rejectRegistrations } from "../api";

export function useApproveRegistrations(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (registrationIds: string[]) => approveRegistrations(conferenceId, registrationIds),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}

export function useRejectRegistrations(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (registrationIds: string[]) => rejectRegistrations(conferenceId, registrationIds),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}
