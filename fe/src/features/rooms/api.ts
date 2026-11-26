// api.ts — gọi API phòng của một hội nghị (quyền Room.Manage).
import { apiClient } from "@/lib/apiClient";
import type { Room, RoomRequest } from "./types";

function roomsPath(conferenceId: string) {
  return `/manage/conferences/${conferenceId}/rooms`;
}

// Backend trả sẵn theo sức chứa giảm dần.
export async function getRooms(conferenceId: string) {
  const response = await apiClient.get<Room[]>(roomsPath(conferenceId));

  return response.data;
}

export async function addRoom(conferenceId: string, request: RoomRequest) {
  await apiClient.post(roomsPath(conferenceId), request);
}

export async function updateRoom(conferenceId: string, roomId: string, request: RoomRequest) {
  await apiClient.put(`${roomsPath(conferenceId)}/${roomId}`, request);
}

export async function deleteRoom(conferenceId: string, roomId: string) {
  await apiClient.delete(`${roomsPath(conferenceId)}/${roomId}`);
}
