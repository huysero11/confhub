// useTicketTypes.ts — hook đọc danh sách loại vé (màn Vé, thẻ Đăng ký ở Tổng quan, bộ lọc màn Đăng ký).
// isEnabled = false khi người dùng không có quyền Ticket.Manage → không gọi API (tránh 403).
import { useQuery } from "@tanstack/react-query";
import { getTicketTypes } from "../api";
import { ticketTypeKeys } from "../queryKeys";

export function useTicketTypes(conferenceId: string, isEnabled = true) {
  return useQuery({
    queryKey: ticketTypeKeys.list(conferenceId),
    queryFn: () => getTicketTypes(conferenceId),
    enabled: isEnabled,
  });
}
