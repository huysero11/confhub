// useTrackMutations.ts — hook thêm / đổi tên / xóa track.
// Xong thì làm mới mọi dữ liệu của hội nghị (track hiện ở thanh track, bộ lọc và bảng phiên).
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { conferenceKeys } from "@/features/conferences/queryKeys";
import { addTrack, deleteTrack, updateTrack } from "../api";
import type { TrackRequest } from "../types";

type UpdateTrackVariables = {
  trackId: string;
  request: TrackRequest;
};

export function useAddTrack(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: TrackRequest) => addTrack(conferenceId, request),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}

export function useUpdateTrack(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ trackId, request }: UpdateTrackVariables) =>
      updateTrack(conferenceId, trackId, request),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}

export function useDeleteTrack(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (trackId: string) => deleteTrack(conferenceId, trackId),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}
