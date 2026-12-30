// queryKeys.ts — khóa cache phía diễn giả, tách khỏi ["conferences", …] của BTC.
// Đăng xuất xóa cả cache (useLogout) nên đổi tài khoản không thấy lời mời của người trước.
export const speakingKeys = {
  all: ["speaking"] as const,
  invitations: ["speaking", "invitations"] as const,
  equipment: (sessionId: string) => ["speaking", "sessions", sessionId, "equipment"] as const,
  availability: (conferenceId: string) =>
    ["speaking", "conferences", conferenceId, "availability"] as const,
};
