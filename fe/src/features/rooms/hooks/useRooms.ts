// useRooms.ts — hook đọc danh sách phòng của hội nghị (Tab Phòng, số liệu Tổng quan).
import { useQuery } from "@tanstack/react-query";
import { getRooms } from "../api";
import { roomKeys } from "../queryKeys";

export function useRooms(conferenceId: string) {
  return useQuery({
    queryKey: roomKeys.list(conferenceId),
    queryFn: () => getRooms(conferenceId),
  });
}
