// useBrowseFilters.ts — bộ lọc Trang chủ đọc / ghi trên địa chỉ trang (?q=xanh&filter=open&page=2).
// Ô tìm ở header Shell B cũng dẫn về "/?q=…" nên hai nơi dùng chung bộ lọc này.
import { useSearchParams } from "react-router";
import { defaultBrowseFilters } from "../queryKeys";
import type { BrowseFilters, PublicConferenceFilter } from "../types";

const filters: PublicConferenceFilter[] = ["upcoming", "open", "past"];

export function useBrowseFilters() {
  const [searchParams, setSearchParams] = useSearchParams();

  // ---------- ĐỌC ----------

  // Giá trị lạ trên địa chỉ (gõ tay) → dùng mặc định.
  const filterParam = searchParams.get("filter");
  const filter = filters.find((value) => value === filterParam) ?? defaultBrowseFilters.filter;
  const pageParam = Number(searchParams.get("page"));
  const page = Number.isInteger(pageParam) && pageParam >= 1 ? pageParam : 1;

  const browseFilters: BrowseFilters = { q: searchParams.get("q") ?? "", filter, page };

  // ---------- GHI ----------

  function writeFilters(nextFilters: BrowseFilters) {
    const params = new URLSearchParams();
    if (nextFilters.q) {
      params.set("q", nextFilters.q);
    }
    if (nextFilters.filter !== defaultBrowseFilters.filter) {
      params.set("filter", nextFilters.filter);
    }
    if (nextFilters.page > 1) {
      params.set("page", String(nextFilters.page));
    }

    setSearchParams(params);
  }

  // Đổi ô tìm / bộ lọc thì về trang 1.
  function setSearchText(q: string) {
    writeFilters({ ...browseFilters, q: q.trim(), page: 1 });
  }

  function setFilter(nextFilter: PublicConferenceFilter) {
    writeFilters({ ...browseFilters, filter: nextFilter, page: 1 });
  }

  function setPage(nextPage: number) {
    writeFilters({ ...browseFilters, page: nextPage });
  }

  function clearFilters() {
    writeFilters(defaultBrowseFilters);
  }

  return { filters: browseFilters, setSearchText, setFilter, setPage, clearFilters };
}
