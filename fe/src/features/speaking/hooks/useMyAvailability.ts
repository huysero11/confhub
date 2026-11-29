// useMyAvailability.ts — hook đọc và lưu giờ rảnh của tôi trong một hội nghị (UC07).
// Lưu xong ghi luôn kết quả (kèm cảnh báo) vào cache giờ rảnh, làm mới lời mời (availabilityDeclared
// đổi) và dữ liệu BTC của hội nghị (bảng diễn giả, khi BTC tự mời mình).
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { conferenceKeys } from "@/features/conferences/queryKeys";
import type { AvailabilityRequest } from "@/features/speakers/types";
import { getMyAvailability, updateMyAvailability } from "../api";
import { speakingKeys } from "../queryKeys";

export function useMyAvailability(conferenceId: string) {
  return useQuery({
    queryKey: speakingKeys.availability(conferenceId),
    queryFn: () => getMyAvailability(conferenceId),
  });
}

export function useUpdateMyAvailability(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: AvailabilityRequest) => updateMyAvailability(conferenceId, request),
    onSuccess: (saved) => {
      queryClient.setQueryData(speakingKeys.availability(conferenceId), saved);

      return Promise.all([
        queryClient.invalidateQueries({ queryKey: speakingKeys.invitations }),
        queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
      ]);
    },
  });
}
