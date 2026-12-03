// useRegistrationMutations.ts — hook đăng ký, sửa chế độ ăn, sửa phiên quan tâm.
// Xong thì làm mới cả đăng ký của tôi lẫn trang công khai (số chỗ còn lại, nhãn "Đã đăng ký", sao quan tâm).
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { browseKeys } from "@/features/browse/queryKeys";
import { register, updateInterests, updatePreferences } from "../api";
import { attendKeys } from "../queryKeys";
import type { PreferencesRequest, RegisterRequest } from "../types";

function useRefreshRegistrationData() {
  const queryClient = useQueryClient();

  return async () => {
    await queryClient.invalidateQueries({ queryKey: attendKeys.all });
    await queryClient.invalidateQueries({ queryKey: browseKeys.all });
  };
}

export function useRegister(conferenceId: string) {
  const refresh = useRefreshRegistrationData();

  return useMutation({
    mutationFn: (request: RegisterRequest) => register(conferenceId, request),
    onSuccess: refresh,
  });
}

export function useUpdatePreferences(conferenceId: string) {
  const refresh = useRefreshRegistrationData();

  return useMutation({
    mutationFn: (request: PreferencesRequest) => updatePreferences(conferenceId, request),
    onSuccess: refresh,
  });
}

export function useUpdateInterests(conferenceId: string) {
  const refresh = useRefreshRegistrationData();

  return useMutation({
    mutationFn: (sessionIds: string[]) => updateInterests(conferenceId, sessionIds),
    onSuccess: refresh,
  });
}
