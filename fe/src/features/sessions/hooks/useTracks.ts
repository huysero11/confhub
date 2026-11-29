// useTracks.ts — hook đọc danh sách track của hội nghị (thanh track, bộ lọc, ô chọn track).
import { useQuery } from "@tanstack/react-query";
import { getTracks } from "../api";
import { sessionKeys } from "../queryKeys";

export function useTracks(conferenceId: string) {
  return useQuery({
    queryKey: sessionKeys.tracks(conferenceId),
    queryFn: () => getTracks(conferenceId),
  });
}
