// api.ts — gọi API danh sách, duyệt, từ chối đăng ký của một hội nghị (quyền Registration.Manage).
import { apiClient } from "@/lib/apiClient";
import type { RegistrationBatchResponse, RegistrationFilters, RegistrationPage } from "./types";

function registrationsPath(conferenceId: string) {
  return `/manage/conferences/${conferenceId}/registrations`;
}

// Chỉ gửi bộ lọc đang dùng (không gửi loại vé / ô tìm trống).
export async function getRegistrations(conferenceId: string, filters: RegistrationFilters) {
  const params: Record<string, string | number> = { status: filters.status, page: filters.page };
  if (filters.ticketTypeId) {
    params.ticketTypeId = filters.ticketTypeId;
  }
  if (filters.q) {
    params.q = filters.q;
  }

  const response = await apiClient.get<RegistrationPage>(registrationsPath(conferenceId), {
    params,
  });

  return response.data;
}

export async function approveRegistrations(conferenceId: string, registrationIds: string[]) {
  const response = await apiClient.post<RegistrationBatchResponse>(
    `${registrationsPath(conferenceId)}/approve`,
    { registrationIds },
  );

  return response.data;
}

export async function rejectRegistrations(conferenceId: string, registrationIds: string[]) {
  const response = await apiClient.post<RegistrationBatchResponse>(
    `${registrationsPath(conferenceId)}/reject`,
    { registrationIds },
  );

  return response.data;
}
