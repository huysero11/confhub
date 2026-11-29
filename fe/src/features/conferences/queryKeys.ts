// queryKeys.ts — khóa cache TanStack Query của hội nghị.
// Mọi khóa bắt đầu bằng "conferences" → invalidate khóa cha conferenceKeys.all là làm mới tất cả
// (danh sách, chi tiết, phòng, track, phiên, diễn giả — các feature khác khai khóa con của
// conferenceKeys.detail).
export const conferenceKeys = {
  all: ["conferences"] as const,
  list: () => ["conferences", "list"] as const,
  detail: (conferenceId: string) => ["conferences", conferenceId] as const,
};
