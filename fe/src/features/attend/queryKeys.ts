// queryKeys.ts — khóa cache đăng ký của người tham dự. Đăng xuất xóa cả cache (useLogout) nên đổi tài
// khoản không thấy đăng ký của người trước.
export const attendKeys = {
  all: ["attend"] as const,
  list: ["attend", "registrations"] as const,
  detail: (conferenceId: string) => ["attend", "registrations", conferenceId] as const,
  agenda: (conferenceId: string) => ["attend", "registrations", conferenceId, "agenda"] as const,
};
