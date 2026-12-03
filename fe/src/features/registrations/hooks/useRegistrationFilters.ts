// useRegistrationFilters.ts — bộ lọc màn Đăng ký đọc / ghi trên địa chỉ trang
// (?status=Waitlisted&ticketTypeId=…&q=…&page=2) → F5 hoặc quay lại vẫn giữ đúng tab, trang.
// Giá trị mặc định (tab Chờ duyệt, trang 1, không lọc) không ghi lên địa chỉ.
import { useSearchParams } from "react-router";
import { defaultRegistrationFilters } from "../queryKeys";
import type { RegistrationFilters, RegistrationTab } from "../types";

const registrationTabs: RegistrationTab[] = [
  "Pending",
  "Approved",
  "Waitlisted",
  "Rejected",
  "All",
];

export function useRegistrationFilters() {
  const [searchParams, setSearchParams] = useSearchParams();

  // ---------- ĐỌC ----------

  // Giá trị lạ trên địa chỉ (gõ tay) → dùng mặc định.
  const statusParam = searchParams.get("status");
  const status = registrationTabs.find((tab) => tab === statusParam) ?? "Pending";
  const pageParam = Number(searchParams.get("page"));
  const page = Number.isInteger(pageParam) && pageParam >= 1 ? pageParam : 1;

  const filters: RegistrationFilters = {
    status,
    ticketTypeId: searchParams.get("ticketTypeId") || null,
    q: searchParams.get("q") ?? "",
    page,
  };

  // ---------- GHI ----------

  function writeFilters(nextFilters: RegistrationFilters) {
    const params = new URLSearchParams();
    if (nextFilters.status !== defaultRegistrationFilters.status) {
      params.set("status", nextFilters.status);
    }
    if (nextFilters.ticketTypeId) {
      params.set("ticketTypeId", nextFilters.ticketTypeId);
    }
    if (nextFilters.q) {
      params.set("q", nextFilters.q);
    }
    if (nextFilters.page > 1) {
      params.set("page", String(nextFilters.page));
    }

    setSearchParams(params);
  }

  // Đổi tab / loại vé / ô tìm thì về trang 1.
  function setStatus(nextStatus: RegistrationTab) {
    writeFilters({ ...filters, status: nextStatus, page: 1 });
  }

  function setTicketTypeId(ticketTypeId: string | null) {
    writeFilters({ ...filters, ticketTypeId, page: 1 });
  }

  function setSearchText(q: string) {
    writeFilters({ ...filters, q: q.trim(), page: 1 });
  }

  function setPage(nextPage: number) {
    writeFilters({ ...filters, page: nextPage });
  }

  return { filters, setStatus, setTicketTypeId, setSearchText, setPage };
}
