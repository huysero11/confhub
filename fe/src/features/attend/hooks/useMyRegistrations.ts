// useMyRegistrations.ts — hook đọc danh sách đăng ký của tôi và chi tiết một đăng ký.
import { useQuery } from "@tanstack/react-query";
import { getMyRegistration, getMyRegistrations } from "../api";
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
