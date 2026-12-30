// api.ts — gọi API của diễn giả (/me/speaking): chỉ cần đăng nhập, backend chỉ trả / cho sửa lời
// mời, yêu cầu thiết bị và giờ rảnh của chính người gọi (BR34, BR36).
import { apiClient } from "@/lib/apiClient";
import type { Availability, AvailabilityRequest } from "@/features/speakers/types";
import type {
  InvitationResponse,
  MyConferenceInvitations,
  NewEquipmentRequest,
  RespondInvitationResult,
  SessionEquipment,
} from "./types";

const basePath = "/me/speaking";

// ---------- LỜI MỜI ----------

export async function getMyInvitations() {
  const response = await apiClient.get<MyConferenceInvitations[]>(basePath);

  return response.data;
}

export async function respondInvitation(sessionId: string, invitationResponse: InvitationResponse) {
  const response = await apiClient.put<RespondInvitationResult>(
    `${basePath}/sessions/${sessionId}`,
    { response: invitationResponse },
  );

  return response.data;
}

// ---------- THIẾT BỊ CỦA PHIÊN ----------

export async function getSessionEquipment(sessionId: string) {
  const response = await apiClient.get<SessionEquipment>(
    `${basePath}/sessions/${sessionId}/equipment`,
  );

  return response.data;
}

export async function requestEquipment(sessionId: string, request: NewEquipmentRequest) {
  await apiClient.post(`${basePath}/sessions/${sessionId}/equipment`, request);
}

export async function updateEquipmentRequest(
  sessionId: string,
  equipmentRequestId: string,
  quantity: number,
) {
  await apiClient.put(`${basePath}/sessions/${sessionId}/equipment/${equipmentRequestId}`, {
    quantity,
  });
}

export async function withdrawEquipmentRequest(sessionId: string, equipmentRequestId: string) {
  await apiClient.delete(`${basePath}/sessions/${sessionId}/equipment/${equipmentRequestId}`);
}

// ---------- GIỜ RẢNH ----------

export async function getMyAvailability(conferenceId: string) {
  const response = await apiClient.get<Availability>(
    `${basePath}/conferences/${conferenceId}/availability`,
  );

  return response.data;
}

// Thay cả bộ giờ rảnh của tôi trong hội nghị (BR39); trả lại bản vừa lưu kèm cảnh báo BR40.
export async function updateMyAvailability(conferenceId: string, request: AvailabilityRequest) {
  const response = await apiClient.put<Availability>(
    `${basePath}/conferences/${conferenceId}/availability`,
    request,
  );

  return response.data;
}
