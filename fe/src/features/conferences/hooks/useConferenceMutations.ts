// useConferenceMutations.ts — hook tạo / sửa / xóa hội nghị.
// Điều hướng và thông báo sau khi xong do component quyết định (mutate(..., { onSuccess })).
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { createConference, deleteConference, updateConference } from "../api";
import { conferenceKeys } from "../queryKeys";
import type { ConferenceDetailsRequest } from "../types";

export function useCreateConference() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: createConference,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: conferenceKeys.list() }),
  });
}

export function useUpdateConference(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: ConferenceDetailsRequest) => updateConference(conferenceId, request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: conferenceKeys.all }),
  });
}

export function useDeleteConference(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: () => deleteConference(conferenceId),
    // Chỉ làm mới danh sách: chi tiết của hội nghị vừa xóa mà gọi lại sẽ bị 404.
    onSuccess: () => queryClient.invalidateQueries({ queryKey: conferenceKeys.list() }),
  });
}
