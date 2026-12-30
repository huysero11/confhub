// useSessionEquipment.ts — hook đọc thiết bị của một phiên mình trình bày và gửi / sửa / rút yêu cầu (UC23).
// Xong (kể cả lỗi: ban tổ chức có thể vừa duyệt) thì tải lại.
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  getSessionEquipment,
  requestEquipment,
  updateEquipmentRequest,
  withdrawEquipmentRequest,
} from "../api";
import { speakingKeys } from "../queryKeys";
import type { NewEquipmentRequest } from "../types";

type UpdateVariables = {
  equipmentRequestId: string;
  quantity: number;
};

export function useSessionEquipment(sessionId: string) {
  return useQuery({
    queryKey: speakingKeys.equipment(sessionId),
    queryFn: () => getSessionEquipment(sessionId),
  });
}

export function useRequestEquipment(sessionId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: NewEquipmentRequest) => requestEquipment(sessionId, request),
    onSettled: () => queryClient.invalidateQueries({ queryKey: speakingKeys.equipment(sessionId) }),
  });
}

export function useUpdateEquipmentRequest(sessionId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ equipmentRequestId, quantity }: UpdateVariables) =>
      updateEquipmentRequest(sessionId, equipmentRequestId, quantity),
    onSettled: () => queryClient.invalidateQueries({ queryKey: speakingKeys.equipment(sessionId) }),
  });
}

export function useWithdrawEquipmentRequest(sessionId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (equipmentRequestId: string) =>
      withdrawEquipmentRequest(sessionId, equipmentRequestId),
    onSettled: () => queryClient.invalidateQueries({ queryKey: speakingKeys.equipment(sessionId) }),
  });
}
