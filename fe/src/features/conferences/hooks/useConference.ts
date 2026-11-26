// useConference.ts — hook đọc chi tiết một hội nghị (thông tin, ngày, khung nghỉ).
// Trang và sidebar cùng gọi với một khóa → TanStack Query chỉ gửi 1 request.
import { useQuery } from "@tanstack/react-query";
import { getConference } from "../api";
import { conferenceKeys } from "../queryKeys";

export function useConference(conferenceId: string) {
  return useQuery({
    queryKey: conferenceKeys.detail(conferenceId),
    queryFn: () => getConference(conferenceId),
  });
}
