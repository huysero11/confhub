// useDayMutations.ts — hook thêm / sửa / xóa ngày tổ chức.
// Xong thì làm mới mọi dữ liệu hội nghị (khoảng ngày ở danh sách, số ngày ở Tổng quan).
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { addDay, deleteDay, updateDay } from "../api";
import { conferenceKeys } from "../queryKeys";
import type { ConferenceDayRequest } from "../types";

type UpdateDayVariables = {
  dayId: string;
  request: ConferenceDayRequest;
};

export function useAddDay(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: ConferenceDayRequest) => addDay(conferenceId, request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: conferenceKeys.all }),
  });
}

export function useUpdateDay(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ dayId, request }: UpdateDayVariables) => updateDay(conferenceId, dayId, request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: conferenceKeys.all }),
  });
}

export function useDeleteDay(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (dayId: string) => deleteDay(conferenceId, dayId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: conferenceKeys.all }),
  });
}
