// useInvitationMutations.ts — hook mời / mời lại / gỡ diễn giả khỏi một phiên (UC05).
// Xong thì làm mới cả hội nghị: chi tiết phiên, bảng phiên (cảnh báo "chưa ai nhận lời"),
// bảng diễn giả, số liệu Tổng quan.
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { conferenceKeys } from "@/features/conferences/queryKeys";
import { inviteSpeaker, reinviteSpeaker, removeSpeaker } from "../api";

type InvitationVariables = {
  sessionId: string;
  speakerId: string;
};

export function useInviteSpeaker(conferenceId: string, sessionId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (email: string) => inviteSpeaker(conferenceId, sessionId, email),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}

export function useReinviteSpeaker(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ sessionId, speakerId }: InvitationVariables) =>
      reinviteSpeaker(conferenceId, sessionId, speakerId),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}

export function useRemoveSpeaker(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ sessionId, speakerId }: InvitationVariables) =>
      removeSpeaker(conferenceId, sessionId, speakerId),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}
