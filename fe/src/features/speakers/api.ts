// api.ts — gọi API diễn giả của BTC (quyền Speaker.Manage): mời / mời lại / gỡ khỏi phiên,
// bảng diễn giả, xem và sửa thay giờ rảnh.
import { apiClient } from "@/lib/apiClient";
import type { Availability, AvailabilityRequest, ConferenceSpeaker } from "./types";

function conferencePath(conferenceId: string) {
  return `/manage/conferences/${conferenceId}`;
}

// ---------- LỜI MỜI TRONG PHIÊN ----------

export async function inviteSpeaker(conferenceId: string, sessionId: string, email: string) {
  await apiClient.post(`${conferencePath(conferenceId)}/sessions/${sessionId}/speakers`, { email });
}

export async function reinviteSpeaker(conferenceId: string, sessionId: string, speakerId: string) {
  await apiClient.post(
    `${conferencePath(conferenceId)}/sessions/${sessionId}/speakers/${speakerId}/reinvite`,
  );
}

export async function removeSpeaker(conferenceId: string, sessionId: string, speakerId: string) {
  await apiClient.delete(
    `${conferencePath(conferenceId)}/sessions/${sessionId}/speakers/${speakerId}`,
  );
}

// ---------- BẢNG DIỄN GIẢ, GIỜ RẢNH ----------

export async function getConferenceSpeakers(conferenceId: string) {
  const response = await apiClient.get<ConferenceSpeaker[]>(
    `${conferencePath(conferenceId)}/speakers`,
  );

  return response.data;
}

export async function getSpeakerAvailability(conferenceId: string, speakerId: string) {
  const response = await apiClient.get<Availability>(
    `${conferencePath(conferenceId)}/speakers/${speakerId}/availability`,
  );

  return response.data;
}

// Trả lại giờ rảnh vừa lưu kèm cảnh báo BR40.
export async function updateSpeakerAvailability(
  conferenceId: string,
  speakerId: string,
  request: AvailabilityRequest,
) {
  const response = await apiClient.put<Availability>(
    `${conferencePath(conferenceId)}/speakers/${speakerId}/availability`,
    request,
  );

  return response.data;
}
