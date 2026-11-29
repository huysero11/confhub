// useSpeakerAvailability.ts — hook đọc và sửa thay giờ rảnh của một diễn giả (BTC, UC05).
// Lưu xong ghi luôn kết quả (kèm cảnh báo) vào cache rồi làm mới cả hội nghị (bảng diễn giả).
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { conferenceKeys } from "@/features/conferences/queryKeys";
import { getSpeakerAvailability, updateSpeakerAvailability } from "../api";
import { speakerKeys } from "../queryKeys";
import type { AvailabilityRequest } from "../types";

export function useSpeakerAvailability(conferenceId: string, speakerId: string) {
  return useQuery({
    queryKey: speakerKeys.availability(conferenceId, speakerId),
    queryFn: () => getSpeakerAvailability(conferenceId, speakerId),
  });
}

export function useUpdateSpeakerAvailability(conferenceId: string, speakerId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: AvailabilityRequest) =>
      updateSpeakerAvailability(conferenceId, speakerId, request),
    onSuccess: (saved) => {
      queryClient.setQueryData(speakerKeys.availability(conferenceId, speakerId), saved);

      return queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) });
    },
  });
}
