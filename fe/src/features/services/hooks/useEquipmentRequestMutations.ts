// useEquipmentRequestMutations.ts — hook ban tổ chức thêm thiết bị cho phiên, duyệt / từ chối yêu cầu.
// Xong (kể cả lỗi: diễn giả có thể vừa rút yêu cầu) thì tải lại danh sách yêu cầu.
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { addEquipment, reviewEquipmentRequest } from "../api";
import { serviceKeys } from "../queryKeys";
import type { AddEquipmentRequest, ReviewEquipmentRequest } from "../types";

type ReviewVariables = {
  equipmentRequestId: string;
  request: ReviewEquipmentRequest;
};

export function useAddEquipment(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: AddEquipmentRequest) => addEquipment(conferenceId, request),
    onSettled: () =>
      queryClient.invalidateQueries({ queryKey: serviceKeys.equipmentRequests(conferenceId) }),
  });
}

export function useReviewEquipmentRequest(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ equipmentRequestId, request }: ReviewVariables) =>
      reviewEquipmentRequest(conferenceId, equipmentRequestId, request),
    onSettled: () =>
      queryClient.invalidateQueries({ queryKey: serviceKeys.equipmentRequests(conferenceId) }),
  });
}
