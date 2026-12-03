// usePublicConferences.ts — hook đọc một trang danh sách hội nghị công khai theo bộ lọc (Trang chủ).
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { getPublicConferences } from "../api";
import { browseKeys } from "../queryKeys";
import type { BrowseFilters } from "../types";

export function usePublicConferences(filters: BrowseFilters) {
  return useQuery({
    queryKey: browseKeys.list(filters),
    queryFn: () => getPublicConferences(filters),
    // Đổi trang / bộ lọc vẫn giữ danh sách cũ tới khi có dữ liệu mới.
    placeholderData: keepPreviousData,
  });
}
