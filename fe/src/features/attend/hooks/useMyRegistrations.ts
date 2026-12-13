// useMyRegistrations.ts — hook đọc danh sách đăng ký của tôi, chi tiết một đăng ký và lịch của tôi.
// Sửa phiên quan tâm làm mới cả nhóm khóa "attend" (useRegistrationMutations) nên lịch của tôi cũng tải lại.
import { useQuery } from "@tanstack/react-query";
import { getMyAgenda, getMyRegistration, getMyRegistrations } from "../api";
import { attendKeys } from "../queryKeys";

export function useMyRegistrations() {
  return useQuery({ queryKey: attendKeys.list, queryFn: getMyRegistrations });
}

export function useMyRegistration(conferenceId: string) {
  return useQuery({
    queryKey: attendKeys.detail(conferenceId),
    queryFn: () => getMyRegistration(conferenceId),
  });
}

export function useMyAgenda(conferenceId: string) {
  return useQuery({
    queryKey: attendKeys.agenda(conferenceId),
    queryFn: () => getMyAgenda(conferenceId),
  });
}
