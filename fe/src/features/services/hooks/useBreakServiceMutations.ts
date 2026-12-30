// useBreakServiceMutations.ts — hook gắn / đổi / gỡ suất của một khung nghỉ.
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { conferenceKeys } from "@/features/conferences/queryKeys";
import { removeBreakService, setBreakService } from "../api";
import type { BreakServiceRequest } from "../types";

// Backend cấp voucher "gồm trong vé" ở nền (RabbitMQ) nên số voucher chưa đổi ngay lúc API trả lời
// → tải lại thêm một lần sau vài giây.
const VOUCHER_REFRESH_DELAY_MS = 3000;

type BreakVariables = {
  dayId: string;
  breakId: string;
};

type SetBreakServiceVariables = BreakVariables & {
  request: BreakServiceRequest;
};

export function useSetBreakService(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ dayId, breakId, request }: SetBreakServiceVariables) =>
      setBreakService(conferenceId, dayId, breakId, request),
    onSuccess: (_result, { request }) => {
      const refresh = () =>
        queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) });

      if (!request.isServiceOptional) {
        setTimeout(() => void refresh(), VOUCHER_REFRESH_DELAY_MS);
      }

      return refresh();
    },
  });
}

export function useRemoveBreakService(conferenceId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ dayId, breakId }: BreakVariables) =>
      removeBreakService(conferenceId, dayId, breakId),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: conferenceKeys.detail(conferenceId) }),
  });
}
