// useAccountFilters.ts — bộ lọc màn Tài khoản đọc / ghi trên địa chỉ trang
// (?status=Active&role=Supplier&q=…&page=2) → F5 hoặc quay lại vẫn giữ đúng tab, trang.
// Giá trị mặc định (tab Chờ duyệt, trang 1, không lọc) không ghi lên địa chỉ.
import { useSearchParams } from "react-router";
import type { RoleCode } from "@/lib/authSession";
import { accountRoles, accountTabs } from "../accountOptions";
import { defaultAccountFilters } from "../queryKeys";
import type { AccountFilters, AccountTab } from "../types";

export function useAccountFilters() {
  const [searchParams, setSearchParams] = useSearchParams();

  // ---------- ĐỌC ----------

  // Giá trị lạ trên địa chỉ (gõ tay) → dùng mặc định.
  const statusParam = searchParams.get("status");
  const roleParam = searchParams.get("role");
  const pageParam = Number(searchParams.get("page"));

  const filters: AccountFilters = {
    status: accountTabs.find((tab) => tab === statusParam) ?? defaultAccountFilters.status,
    role: accountRoles.find((role) => role === roleParam) ?? null,
    q: searchParams.get("q") ?? "",
    page: Number.isInteger(pageParam) && pageParam >= 1 ? pageParam : 1,
  };

  // ---------- GHI ----------

  function writeFilters(nextFilters: AccountFilters) {
    const params = new URLSearchParams();
    if (nextFilters.status !== defaultAccountFilters.status) {
      params.set("status", nextFilters.status);
    }
    if (nextFilters.role) {
      params.set("role", nextFilters.role);
    }
    if (nextFilters.q) {
      params.set("q", nextFilters.q);
    }
    if (nextFilters.page > 1) {
      params.set("page", String(nextFilters.page));
    }

    setSearchParams(params);
  }

  // Đổi tab / vai trò / ô tìm thì về trang 1.
  function setStatus(status: AccountTab) {
    writeFilters({ ...filters, status, page: 1 });
  }

  function setRole(role: RoleCode | null) {
    writeFilters({ ...filters, role, page: 1 });
  }

  function setSearchText(q: string) {
    writeFilters({ ...filters, q: q.trim(), page: 1 });
  }

  function setPage(page: number) {
    writeFilters({ ...filters, page });
  }

  return { filters, setStatus, setRole, setSearchText, setPage };
}
