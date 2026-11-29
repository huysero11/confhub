// useSessions.ts — hook đọc danh sách phiên (kèm diễn giả tóm tắt + mã cảnh báo BR30) và
// chi tiết một phiên (diễn giả có email, đơn vị — dùng trong ngăn kéo phiên).
import { useQuery } from "@tanstack/react-query";
import { getSession, getSessions } from "../api";
import { sessionKeys } from "../queryKeys";

export function useSessions(conferenceId: string) {
  return useQuery({
    queryKey: sessionKeys.list(conferenceId),
    queryFn: () => getSessions(conferenceId),
  });
}

export function useSession(conferenceId: string, sessionId: string) {
  return useQuery({
    queryKey: sessionKeys.detail(conferenceId, sessionId),
    queryFn: () => getSession(conferenceId, sessionId),
  });
}
