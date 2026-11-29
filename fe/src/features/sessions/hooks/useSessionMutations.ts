// useSessionMutations.ts — hook thêm / sửa / xóa phiên.
// Xong thì làm mới cả hội nghị (bảng phiên, cảnh báo, bảng diễn giả, số liệu Tổng quan) và
// danh sách hội nghị (số phiên trên thẻ).
import { useMutation, useQueryClient, type QueryClient } from "@tanstack/react-query";
import { conferenceKeys } from "@/features/conferences/queryKeys";
import { addSession, deleteSession, updateSession } from "../api";
import { sessionKeys } from "../queryKeys";
import type { SessionRequest } from "../types";

type UpdateSessionVariables = {
  sessionId: string;
  request: SessionRequest;
};

export function useAddSession(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: SessionRequest) => addSession(conferenceId, request),
    onSuccess: () => refreshConference(queryClient, conferenceId),
  });
}

export function useUpdateSession(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ sessionId, request }: UpdateSessionVariables) =>
      updateSession(conferenceId, sessionId, request),
    onSuccess: () => refreshConference(queryClient, conferenceId),
  });
}

export function useDeleteSession(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (sessionId: string) => deleteSession(conferenceId, sessionId),
    onSuccess: (_, sessionId) => {
      // Bỏ chi tiết của phiên vừa xóa trước, nếu không ngăn kéo còn mở sẽ gọi lại → 404.
      queryClient.removeQueries({ queryKey: sessionKeys.detail(conferenceId, sessionId) });

      return refreshConference(queryClient, conferenceId);
    },
  });
}

// ---------- LÀM MỚI ----------

// Helper của 3 hook trên (cùng file): hội nghị + danh sách hội nghị.
function refreshConference(queryClient: QueryClient, conferenceId: string) {
  return Promise.all([
    queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
    queryClient.invalidateQueries({ queryKey: conferenceKeys.list() }),
  ]);
}
