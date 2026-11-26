// useBreakMutations.ts — hook thêm / sửa / xóa khung nghỉ của một ngày.
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { addBreak, deleteBreak, updateBreak } from "../api";
import { conferenceKeys } from "../queryKeys";
import type { BreakSlotRequest } from "../types";

type AddBreakVariables = {
  dayId: string;
  request: BreakSlotRequest;
};

type UpdateBreakVariables = {
  dayId: string;
  breakId: string;
  request: BreakSlotRequest;
};

type DeleteBreakVariables = {
  dayId: string;
  breakId: string;
};

export function useAddBreak(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ dayId, request }: AddBreakVariables) => addBreak(conferenceId, dayId, request),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}

export function useUpdateBreak(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ dayId, breakId, request }: UpdateBreakVariables) =>
      updateBreak(conferenceId, dayId, breakId, request),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}

export function useDeleteBreak(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ dayId, breakId }: DeleteBreakVariables) =>
      deleteBreak(conferenceId, dayId, breakId),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}
