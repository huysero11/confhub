// useScheduleVersions.ts — hook đọc danh sách bản lịch và chi tiết một bản.
// Có bản đang chạy thì hỏi lại mỗi 2 giây tới khi chạy xong (BR65); trang Lịch, Tổng quan, sidebar dùng chung cache.
import { useQuery } from "@tanstack/react-query";
import { getScheduleVersion, getScheduleVersions } from "../api";
import { scheduleKeys } from "../queryKeys";

export const SCHEDULE_POLL_MS = 2000;

// isEnabled = false khi người dùng không có quyền Schedule.Manage → không gọi API (tránh 403).
export function useScheduleVersions(conferenceId: string, isEnabled = true) {
  return useQuery({
    queryKey: scheduleKeys.versions(conferenceId),
    queryFn: () => getScheduleVersions(conferenceId),
    enabled: isEnabled,
    refetchInterval: (query) => (query.state.data?.runningVersionId ? SCHEDULE_POLL_MS : false),
  });
}

// versionId null (chưa có bản nào) thì không gọi.
export function useScheduleVersion(conferenceId: string, versionId: string | null) {
  return useQuery({
    queryKey: scheduleKeys.version(conferenceId, versionId ?? ""),
    queryFn: () => getScheduleVersion(conferenceId, versionId ?? ""),
    enabled: versionId !== null,
    refetchInterval: (query) => (query.state.data?.status === "Running" ? SCHEDULE_POLL_MS : false),
  });
}
