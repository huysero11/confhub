// useConferenceSpeakers.ts — hook đọc bảng diễn giả của hội nghị (mỗi người: các phiên được mời
// + giờ rảnh đã tóm tắt theo ngày).
import { useQuery } from "@tanstack/react-query";
import { getConferenceSpeakers } from "../api";
import { speakerKeys } from "../queryKeys";

export function useConferenceSpeakers(conferenceId: string) {
  return useQuery({
    queryKey: speakerKeys.list(conferenceId),
    queryFn: () => getConferenceSpeakers(conferenceId),
  });
}
