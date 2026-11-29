// useMyInvitations.ts — hook đọc lời mời trình bày của tôi, gom theo hội nghị.
import { useQuery } from "@tanstack/react-query";
import { getMyInvitations } from "../api";
import { speakingKeys } from "../queryKeys";

export function useMyInvitations() {
  return useQuery({
    queryKey: speakingKeys.invitations,
    queryFn: getMyInvitations,
  });
}
