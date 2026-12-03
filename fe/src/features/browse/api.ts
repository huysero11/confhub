// api.ts — gọi API công khai của hội nghị (không cần đăng nhập; có token thì backend trả thêm phần "của tôi").
import { apiClient } from "@/lib/apiClient";
import type {
  BrowseFilters,
  Program,
  PublicConferenceDetail,
  PublicConferencePage,
  PublicSession,
} from "./types";

const conferencesPath = "/conferences";

// Ô tìm trống thì không gửi q.
export async function getPublicConferences(filters: BrowseFilters) {
  const params: Record<string, string | number> = { filter: filters.filter, page: filters.page };
  if (filters.q) {
    params.q = filters.q;
  }

  const response = await apiClient.get<PublicConferencePage>(conferencesPath, { params });

  return response.data;
}

export async function getPublicConference(conferenceId: string) {
  const response = await apiClient.get<PublicConferenceDetail>(
    `${conferencesPath}/${conferenceId}`,
  );

  return response.data;
}

export async function getProgram(conferenceId: string) {
  const response = await apiClient.get<Program>(`${conferencesPath}/${conferenceId}/program`);

  return response.data;
}

export async function getPublicSession(conferenceId: string, sessionId: string) {
  const response = await apiClient.get<PublicSession>(
    `${conferencesPath}/${conferenceId}/sessions/${sessionId}`,
  );

  return response.data;
}
