// usePublicConference.ts — hook đọc chi tiết công khai và chương trình của một hội nghị.
// Khóa kèm id người xem vì backend trả thêm phần "của tôi" khi có token.
import { useQuery } from "@tanstack/react-query";
import { useAuthSession } from "@/features/auth/hooks/useAuthSession";
import { getProgram, getPublicConference, getPublicSession } from "../api";
import { browseKeys } from "../queryKeys";

export function usePublicConference(conferenceId: string) {
  const viewerId = useAuthSession()?.user.id ?? "guest";

  return useQuery({
    queryKey: browseKeys.detail(conferenceId, viewerId),
    queryFn: () => getPublicConference(conferenceId),
  });
}

export function useProgram(conferenceId: string) {
  const viewerId = useAuthSession()?.user.id ?? "guest";

  return useQuery({
    queryKey: browseKeys.program(conferenceId, viewerId),
    queryFn: () => getProgram(conferenceId),
  });
}

// sessionId null → ngăn kéo đang đóng, không gọi API.
export function usePublicSession(conferenceId: string, sessionId: string | null) {
  return useQuery({
    queryKey: browseKeys.session(conferenceId, sessionId ?? ""),
    queryFn: () => getPublicSession(conferenceId, sessionId ?? ""),
    enabled: sessionId !== null,
  });
}
