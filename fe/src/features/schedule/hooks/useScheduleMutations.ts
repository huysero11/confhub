// useScheduleMutations.ts — hook chạy, xếp lại, xóa, công bố bản lịch và chỉnh tay một phiên.
import { useMutation, useQueryClient, type QueryClient } from "@tanstack/react-query";
import { conferenceKeys } from "@/features/conferences/queryKeys";
import {
  deleteScheduleVersion,
  placeSession,
  publishScheduleVersion,
  rescheduleVersion,
  runSchedule,
  setSessionLock,
  unplaceSession,
} from "../api";
import { scheduleKeys } from "../queryKeys";
import type { PlacementRequest, RunScheduleRequest, ScheduleVersionDetail } from "../types";

type RescheduleVariables = {
  versionId: string;
  lockedSessionIds: string[];
};

type PlaceVariables = {
  sessionId: string;
  placement: PlacementRequest;
};

type LockVariables = {
  sessionId: string;
  isLocked: boolean;
};

// ---------- BẢN LỊCH ----------

export function useRunSchedule(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: RunScheduleRequest) => runSchedule(conferenceId, request),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: scheduleKeys.versions(conferenceId) }),
  });
}

export function useReschedule(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ versionId, lockedSessionIds }: RescheduleVariables) =>
      rescheduleVersion(conferenceId, versionId, lockedSessionIds),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: scheduleKeys.versions(conferenceId) }),
  });
}

export function useDeleteScheduleVersion(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (versionId: string) => deleteScheduleVersion(conferenceId, versionId),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: scheduleKeys.versions(conferenceId) }),
  });
}

// Công bố đổi trạng thái hội nghị (Scheduled) và số phiên ở phòng / ngày → làm mới mọi dữ liệu hội nghị.
export function usePublishScheduleVersion(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (versionId: string) => publishScheduleVersion(conferenceId, versionId),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}

// ---------- CHỈNH TAY MỘT PHIÊN ----------

export function usePlaceSession(conferenceId: string, versionId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ sessionId, placement }: PlaceVariables) =>
      placeSession(conferenceId, versionId, sessionId, placement),
    onSuccess: (detail) => applyEditedVersion(queryClient, conferenceId, detail),
  });
}

export function useUnplaceSession(conferenceId: string, versionId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (sessionId: string) => unplaceSession(conferenceId, versionId, sessionId),
    onSuccess: (detail) => applyEditedVersion(queryClient, conferenceId, detail),
  });
}

// Ghim không đổi vị trí nên API không trả chi tiết → đọc lại bản.
export function useSetSessionLock(conferenceId: string, versionId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ sessionId, isLocked }: LockVariables) =>
      setSessionLock(conferenceId, versionId, sessionId, isLocked),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: scheduleKeys.version(conferenceId, versionId) }),
  });
}

// Helper của usePlaceSession, useUnplaceSession (cùng file): response là chi tiết bản mới → thay cache
// (không gọi GET lại); danh sách bản đọc lại vì chỉ số đã lưu đổi; ô gợi ý cũ bỏ đi vì lịch đã đổi.
function applyEditedVersion(
  queryClient: QueryClient,
  conferenceId: string,
  detail: ScheduleVersionDetail,
) {
  queryClient.setQueryData(scheduleKeys.version(conferenceId, detail.id), detail);
  queryClient.removeQueries({
    queryKey: [...scheduleKeys.version(conferenceId, detail.id), "options"],
  });

  return queryClient.invalidateQueries({
    queryKey: scheduleKeys.versions(conferenceId),
    exact: true,
  });
}
