// useRegistrations.ts — hook đọc một trang đăng ký theo bộ lọc (màn Đăng ký) và số đếm theo trạng thái
// (Badge ở sidebar, thẻ Đăng ký ở Tổng quan).
// isEnabled = false khi người dùng không có quyền Registration.Manage → không gọi API (tránh 403).
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { getRegistrations } from "../api";
import { defaultRegistrationFilters, registrationKeys } from "../queryKeys";
import type { RegistrationFilters } from "../types";

export function useRegistrations(
  conferenceId: string,
  filters: RegistrationFilters,
  isEnabled = true,
) {
  return useQuery({
    queryKey: registrationKeys.page(conferenceId, filters),
    queryFn: () => getRegistrations(conferenceId, filters),
    enabled: isEnabled,
    // Đổi trang / tab vẫn giữ bảng cũ tới khi có dữ liệu mới (không nháy trang trống).
    placeholderData: keepPreviousData,
  });
}

// Số đếm không phụ thuộc bộ lọc → đọc trang mặc định là đủ.
export function useRegistrationCounts(conferenceId: string, isEnabled = true) {
  const registrationsQuery = useRegistrations(conferenceId, defaultRegistrationFilters, isEnabled);

  return registrationsQuery.data?.counts;
}
