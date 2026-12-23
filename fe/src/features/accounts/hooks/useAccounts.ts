// useAccounts.ts — hook đọc một trang tài khoản theo bộ lọc.
// Sidebar cũng dùng (với bộ lọc mặc định) để lấy số chờ duyệt cho Badge.
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { getAccounts } from "../api";
import { accountKeys } from "../queryKeys";
import type { AccountFilters } from "../types";

export function useAccounts(filters: AccountFilters) {
  return useQuery({
    queryKey: accountKeys.page(filters),
    queryFn: () => getAccounts(filters),
    // Đổi trang / tab vẫn giữ bảng cũ tới khi có dữ liệu mới (không nháy trang trống).
    placeholderData: keepPreviousData,
  });
}
