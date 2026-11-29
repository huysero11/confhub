// useRespondInvitation.ts — hook nhận lời / từ chối / rút lui một lời mời (UC06).
// Xong (kể cả lỗi — trạng thái có thể đã đổi ở nơi khác) thì tải lại lời mời; làm mới thêm dữ liệu
// BTC của hội nghị vì người phản hồi có thể chính là BTC tự mời mình (BR32).
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { conferenceKeys } from "@/features/conferences/queryKeys";
import { respondInvitation } from "../api";
import { speakingKeys } from "../queryKeys";
import type { InvitationResponse } from "../types";

export type RespondInvitationVariables = {
  conferenceId: string;
  sessionId: string;
  response: InvitationResponse;
};

export function useRespondInvitation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ sessionId, response }: RespondInvitationVariables) =>
      respondInvitation(sessionId, response),
    onSettled: (_result, _failure, { conferenceId }) =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: speakingKeys.all }),
        queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
      ]),
  });
}
