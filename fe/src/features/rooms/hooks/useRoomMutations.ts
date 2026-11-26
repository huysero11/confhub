// useRoomMutations.ts — hook thêm / sửa / xóa phòng.
// Xong thì làm mới mọi dữ liệu hội nghị (bảng phòng, số phòng ở danh sách và Tổng quan).
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { conferenceKeys } from "@/features/conferences/queryKeys";
import { addRoom, deleteRoom, updateRoom } from "../api";
import type { RoomRequest } from "../types";

type UpdateRoomVariables = {
  roomId: string;
  request: RoomRequest;
};

export function useAddRoom(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: RoomRequest) => addRoom(conferenceId, request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: conferenceKeys.all }),
  });
}

export function useUpdateRoom(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ roomId, request }: UpdateRoomVariables) =>
      updateRoom(conferenceId, roomId, request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: conferenceKeys.all }),
  });
}

export function useDeleteRoom(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (roomId: string) => deleteRoom(conferenceId, roomId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: conferenceKeys.all }),
  });
}
