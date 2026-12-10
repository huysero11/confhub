// usePlacementOptions.ts — hook đọc các ô (ngày × giờ × phòng) mà một phiên đặt vừa, kèm mã vi phạm (BR71).
// Gọi khi bắt đầu kéo phiên và khi mở ngăn kéo phiên của bản nháp; sessionId null thì không gọi.
import { useQuery } from "@tanstack/react-query";
import { getPlacementOptions } from "../api";
import { scheduleKeys } from "../queryKeys";

export function usePlacementOptions(
  conferenceId: string,
  versionId: string,
  sessionId: string | null,
) {
  return useQuery({
    queryKey: scheduleKeys.options(conferenceId, versionId, sessionId ?? ""),
    queryFn: () => getPlacementOptions(conferenceId, versionId, sessionId ?? ""),
    enabled: sessionId !== null,
    // Lịch đổi sau mỗi lần đặt → luôn lấy mới khi bắt đầu kéo.
    staleTime: 0,
  });
}
