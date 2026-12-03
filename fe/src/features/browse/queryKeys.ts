// queryKeys.ts — khóa cache trang công khai, tách khỏi ["conferences", …] của BTC.
// Chi tiết và chương trình có phần "của tôi" → khóa kèm id người xem ("guest" khi chưa đăng nhập),
// đăng nhập / đổi tài khoản là khóa khác, không thấy dữ liệu của người trước.
import type { BrowseFilters } from "./types";

export const browseKeys = {
  all: ["browse"] as const,
  list: (filters: BrowseFilters) => ["browse", "list", filters] as const,
  detail: (conferenceId: string, viewerId: string) =>
    ["browse", "conferences", conferenceId, viewerId] as const,
  program: (conferenceId: string, viewerId: string) =>
    ["browse", "conferences", conferenceId, viewerId, "program"] as const,
  session: (conferenceId: string, sessionId: string) =>
    ["browse", "conferences", conferenceId, "sessions", sessionId] as const,
};

export const defaultBrowseFilters: BrowseFilters = { q: "", filter: "upcoming", page: 1 };
