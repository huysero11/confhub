// api.ts — gọi API track và phiên của một hội nghị (quyền Session.Manage).
import type { CreatedIdResponse } from "@/features/conferences/types";
import { apiClient } from "@/lib/apiClient";
import type { SessionDetail, SessionListItem, SessionRequest, Track, TrackRequest } from "./types";

function conferencePath(conferenceId: string) {
  return `/manage/conferences/${conferenceId}`;
}

// ---------- TRACK ----------

// Backend trả theo thứ tự tạo (thứ tự này quyết định màu track).
export async function getTracks(conferenceId: string) {
  const response = await apiClient.get<Track[]>(`${conferencePath(conferenceId)}/tracks`);

  return response.data;
}

export async function addTrack(conferenceId: string, request: TrackRequest) {
  await apiClient.post(`${conferencePath(conferenceId)}/tracks`, request);
}

export async function updateTrack(conferenceId: string, trackId: string, request: TrackRequest) {
  await apiClient.put(`${conferencePath(conferenceId)}/tracks/${trackId}`, request);
}

export async function deleteTrack(conferenceId: string, trackId: string) {
  await apiClient.delete(`${conferencePath(conferenceId)}/tracks/${trackId}`);
}

// ---------- PHIÊN ----------

export async function getSessions(conferenceId: string) {
  const response = await apiClient.get<SessionListItem[]>(
    `${conferencePath(conferenceId)}/sessions`,
  );

  return response.data;
}

export async function addSession(conferenceId: string, request: SessionRequest) {
  const response = await apiClient.post<CreatedIdResponse>(
    `${conferencePath(conferenceId)}/sessions`,
    request,
  );

  return response.data;
}

export async function getSession(conferenceId: string, sessionId: string) {
  const response = await apiClient.get<SessionDetail>(
    `${conferencePath(conferenceId)}/sessions/${sessionId}`,
  );

  return response.data;
}

export async function updateSession(
  conferenceId: string,
  sessionId: string,
  request: SessionRequest,
) {
  await apiClient.put(`${conferencePath(conferenceId)}/sessions/${sessionId}`, request);
}

export async function deleteSession(conferenceId: string, sessionId: string) {
  await apiClient.delete(`${conferencePath(conferenceId)}/sessions/${sessionId}`);
}
