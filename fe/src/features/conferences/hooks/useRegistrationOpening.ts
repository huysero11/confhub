// useRegistrationOpening.ts — hook mở (cũng là gia hạn, mở lại) và đóng đăng ký của hội nghị (BR45, BR46).
// Trạng thái hội nghị đổi ở cả danh sách, sidebar, Tổng quan → làm mới mọi dữ liệu hội nghị.
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { closeRegistration, openRegistration } from "../api";
import { conferenceKeys } from "../queryKeys";
import type { OpenRegistrationRequest } from "../types";

export function useOpenRegistration(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: OpenRegistrationRequest) => openRegistration(conferenceId, request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: conferenceKeys.all }),
  });
}

export function useCloseRegistration(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: () => closeRegistration(conferenceId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: conferenceKeys.all }),
  });
}
