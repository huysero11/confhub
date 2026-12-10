// api.ts — gọi API xếp lịch của một hội nghị (quyền Schedule.Manage).
import { apiClient } from "@/lib/apiClient";
import type {
  PlacementOptions,
  PlacementRequest,
  PublishResponse,
  RunScheduleRequest,
  RunScheduleResponse,
  ScheduleVersionDetail,
  ScheduleVersionList,
} from "./types";

function versionsPath(conferenceId: string) {
  return `/manage/conferences/${conferenceId}/schedule-versions`;
}

function itemPath(conferenceId: string, versionId: string, sessionId: string) {
  return `${versionsPath(conferenceId)}/${versionId}/items/${sessionId}`;
}

// ---------- BẢN LỊCH ----------

export async function getScheduleVersions(conferenceId: string) {
  const response = await apiClient.get<ScheduleVersionList>(versionsPath(conferenceId));

  return response.data;
}

export async function getScheduleVersion(conferenceId: string, versionId: string) {
  const response = await apiClient.get<ScheduleVersionDetail>(
    `${versionsPath(conferenceId)}/${versionId}`,
  );

  return response.data;
}

export async function runSchedule(conferenceId: string, request: RunScheduleRequest) {
  const response = await apiClient.post<RunScheduleResponse>(versionsPath(conferenceId), request);

  return response.data;
}

export async function rescheduleVersion(
  conferenceId: string,
  versionId: string,
  lockedSessionIds: string[],
) {
  const response = await apiClient.post<RunScheduleResponse>(
    `${versionsPath(conferenceId)}/${versionId}/reschedule`,
    { lockedSessionIds },
  );

  return response.data;
}

export async function deleteScheduleVersion(conferenceId: string, versionId: string) {
  await apiClient.delete(`${versionsPath(conferenceId)}/${versionId}`);
}

export async function publishScheduleVersion(conferenceId: string, versionId: string) {
  const response = await apiClient.post<PublishResponse>(
    `${versionsPath(conferenceId)}/${versionId}/publish`,
  );

  return response.data;
}

// ---------- CHỈNH TAY MỘT PHIÊN ----------

export async function getPlacementOptions(
  conferenceId: string,
  versionId: string,
  sessionId: string,
) {
  const response = await apiClient.get<PlacementOptions>(
    `${itemPath(conferenceId, versionId, sessionId)}/options`,
  );

  return response.data;
}

// Đặt và bỏ xếp trả lại chi tiết bản (cùng dạng GET) để thay luôn dữ liệu trong cache.
export async function placeSession(
  conferenceId: string,
  versionId: string,
  sessionId: string,
  request: PlacementRequest,
) {
  const response = await apiClient.put<ScheduleVersionDetail>(
    `${itemPath(conferenceId, versionId, sessionId)}/placement`,
    request,
  );

  return response.data;
}

export async function unplaceSession(conferenceId: string, versionId: string, sessionId: string) {
  const response = await apiClient.delete<ScheduleVersionDetail>(
    `${itemPath(conferenceId, versionId, sessionId)}/placement`,
  );

  return response.data;
}

export async function setSessionLock(
  conferenceId: string,
  versionId: string,
  sessionId: string,
  isLocked: boolean,
) {
  await apiClient.put(`${itemPath(conferenceId, versionId, sessionId)}/lock`, { isLocked });
}
