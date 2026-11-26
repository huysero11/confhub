// queryKeys.ts — khóa cache TanStack Query của hội nghị.
// Mọi khóa bắt đầu bằng "conferences" → invalidate khóa cha conferenceKeys.all là làm mới tất cả
// (danh sách, chi tiết, phòng, track, phiên).
export const conferenceKeys = {
  all: ["conferences"] as const,
  list: () => ["conferences", "list"] as const,
  detail: (conferenceId: string) => ["conferences", conferenceId] as const,
  tracks: (conferenceId: string) => ["conferences", conferenceId, "tracks"] as const,
  sessions: (conferenceId: string) => ["conferences", conferenceId, "sessions"] as const,
};
