// api.ts — gọi API quản lý hội nghị, ngày, khung nghỉ (mỗi hàm một endpoint).
// Quyền: Conference.Manage.
import { apiClient } from "@/lib/apiClient";
import type {
  BreakSlotRequest,
  ConferenceDayRequest,
  ConferenceDetail,
  ConferenceDetailsRequest,
  ConferenceListItem,
  CreateConferenceRequest,
  CreatedIdResponse,
  OpenRegistrationRequest,
  RegistrationStateResponse,
} from "./types";

const conferencesPath = "/manage/conferences";

// ---------- HỘI NGHỊ ----------

export async function getMyConferences() {
  const response = await apiClient.get<ConferenceListItem[]>(conferencesPath);

  return response.data;
}

export async function createConference(request: CreateConferenceRequest) {
  const response = await apiClient.post<CreatedIdResponse>(conferencesPath, request);

  return response.data;
}

export async function getConference(conferenceId: string) {
  const response = await apiClient.get<ConferenceDetail>(`${conferencesPath}/${conferenceId}`);

  return response.data;
}

export async function updateConference(conferenceId: string, request: ConferenceDetailsRequest) {
  await apiClient.put(`${conferencesPath}/${conferenceId}`, request);
}

export async function deleteConference(conferenceId: string) {
  await apiClient.delete(`${conferencesPath}/${conferenceId}`);
}

// ---------- MỞ / ĐÓNG ĐĂNG KÝ ----------

export async function openRegistration(conferenceId: string, request: OpenRegistrationRequest) {
  const response = await apiClient.post<RegistrationStateResponse>(
    `${conferencesPath}/${conferenceId}/registration/open`,
    request,
  );

  return response.data;
}

export async function closeRegistration(conferenceId: string) {
  const response = await apiClient.post<RegistrationStateResponse>(
    `${conferencesPath}/${conferenceId}/registration/close`,
  );

  return response.data;
}

// ---------- NGÀY ----------

export async function addDay(conferenceId: string, request: ConferenceDayRequest) {
  await apiClient.post(`${conferencesPath}/${conferenceId}/days`, request);
}

export async function updateDay(
  conferenceId: string,
  dayId: string,
  request: ConferenceDayRequest,
) {
  await apiClient.put(`${conferencesPath}/${conferenceId}/days/${dayId}`, request);
}

export async function deleteDay(conferenceId: string, dayId: string) {
  await apiClient.delete(`${conferencesPath}/${conferenceId}/days/${dayId}`);
}

// ---------- KHUNG NGHỈ ----------

export async function addBreak(conferenceId: string, dayId: string, request: BreakSlotRequest) {
  await apiClient.post(`${conferencesPath}/${conferenceId}/days/${dayId}/breaks`, request);
}

export async function updateBreak(
  conferenceId: string,
  dayId: string,
  breakId: string,
  request: BreakSlotRequest,
) {
  await apiClient.put(
    `${conferencesPath}/${conferenceId}/days/${dayId}/breaks/${breakId}`,
    request,
  );
}

export async function deleteBreak(conferenceId: string, dayId: string, breakId: string) {
  await apiClient.delete(`${conferencesPath}/${conferenceId}/days/${dayId}/breaks/${breakId}`);
}
