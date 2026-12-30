// api.ts — gọi API đăng ký của người tham dự (cần đăng nhập; backend chỉ đọc đăng ký của người gọi).
import { apiClient } from "@/lib/apiClient";
import type {
  MyAgenda,
  MyRegistration,
  MyRegistrationListItem,
  PreferencesRequest,
  RegisterRequest,
  RegisterResponse,
} from "./types";

const myRegistrationsPath = "/me/registrations";

export async function register(conferenceId: string, request: RegisterRequest) {
  const response = await apiClient.post<RegisterResponse>(
    `/conferences/${conferenceId}/registrations`,
    request,
  );

  return response.data;
}

export async function getMyRegistrations() {
  const response = await apiClient.get<MyRegistrationListItem[]>(myRegistrationsPath);

  return response.data;
}

export async function getMyRegistration(conferenceId: string) {
  const response = await apiClient.get<MyRegistration>(`${myRegistrationsPath}/${conferenceId}`);

  return response.data;
}

export async function getMyAgenda(conferenceId: string) {
  const response = await apiClient.get<MyAgenda>(`${myRegistrationsPath}/${conferenceId}/agenda`);

  return response.data;
}

export async function updatePreferences(conferenceId: string, request: PreferencesRequest) {
  await apiClient.put(`${myRegistrationsPath}/${conferenceId}`, request);
}

// Gửi cả bộ suất tự chọn sau khi đổi (backend thay cả bộ).
export async function updateMeals(conferenceId: string, breakIds: string[]) {
  await apiClient.put(`${myRegistrationsPath}/${conferenceId}/meals`, { breakIds });
}

// Gửi cả bộ phiên quan tâm sau khi đổi (backend thay cả bộ).
export async function updateInterests(conferenceId: string, sessionIds: string[]) {
  await apiClient.put(`${myRegistrationsPath}/${conferenceId}/interests`, { sessionIds });
}
