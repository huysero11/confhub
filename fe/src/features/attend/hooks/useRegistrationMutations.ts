// useRegistrationMutations.ts — hook đăng ký, sửa suất ăn, sửa phiên quan tâm.
// Xong thì làm mới cả đăng ký của tôi lẫn trang công khai (số chỗ còn lại, nhãn "Đã đăng ký", sao quan tâm).
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { browseKeys } from "@/features/browse/queryKeys";
import { register, updateInterests, updateMeals, updatePreferences } from "../api";
import { attendKeys } from "../queryKeys";
import type { MealChoices, RegisterRequest } from "../types";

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

// Một nút Lưu gọi 2 API lần lượt. Tải lại cả khi lỗi: API sau hỏng thì API trước vẫn đã lưu.
export function useUpdateMealChoices(conferenceId: string) {
  const refresh = useRefreshRegistrationData();

  return useMutation({
    mutationFn: async ({ dietType, allergies, optionalBreakIds }: MealChoices) => {
      await updatePreferences(conferenceId, { dietType, allergies });

      if (optionalBreakIds) {
        await updateMeals(conferenceId, optionalBreakIds);
      }
    },
    onSettled: refresh,
  });
}

export function useUpdateInterests(conferenceId: string) {
  const refresh = useRefreshRegistrationData();

  return useMutation({
    mutationFn: (sessionIds: string[]) => updateInterests(conferenceId, sessionIds),
    onSuccess: refresh,
  });
}
