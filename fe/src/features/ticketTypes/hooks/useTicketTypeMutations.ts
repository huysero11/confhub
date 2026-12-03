// useTicketTypeMutations.ts — hook thêm / sửa / xóa loại vé.
// Xong thì làm mới dữ liệu của hội nghị: bảng vé, thẻ Đăng ký ở Tổng quan, màn Đăng ký (người được đôn).
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { conferenceKeys } from "@/features/conferences/queryKeys";
import { addTicketType, deleteTicketType, updateTicketType } from "../api";
import type { TicketTypeRequest } from "../types";

type UpdateTicketTypeVariables = {
  ticketTypeId: string;
  request: TicketTypeRequest;
};

export function useAddTicketType(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: TicketTypeRequest) => addTicketType(conferenceId, request),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}

export function useUpdateTicketType(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ ticketTypeId, request }: UpdateTicketTypeVariables) =>
      updateTicketType(conferenceId, ticketTypeId, request),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}

export function useDeleteTicketType(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (ticketTypeId: string) => deleteTicketType(conferenceId, ticketTypeId),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}
