// useServiceItemMutations.ts — hook thêm / sửa / xóa mặt hàng. Xong thì làm mới dữ liệu của hội nghị.
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { conferenceKeys } from "@/features/conferences/queryKeys";
import { addServiceItem, deleteServiceItem, updateServiceItem } from "../api";
import type { CreateServiceItemRequest, UpdateServiceItemRequest } from "../types";

type UpdateServiceItemVariables = {
  serviceItemId: string;
  request: UpdateServiceItemRequest;
};

export function useAddServiceItem(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: CreateServiceItemRequest) => addServiceItem(conferenceId, request),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}

export function useUpdateServiceItem(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ serviceItemId, request }: UpdateServiceItemVariables) =>
      updateServiceItem(conferenceId, serviceItemId, request),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}

export function useDeleteServiceItem(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (serviceItemId: string) => deleteServiceItem(conferenceId, serviceItemId),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}
