// queryKeys.ts — khóa cache track và phiên; nằm dưới ["conferences", id] để invalidate khóa của
// hội nghị là làm mới cả track, phiên.
export const sessionKeys = {
  tracks: (conferenceId: string) => ["conferences", conferenceId, "tracks"] as const,
  list: (conferenceId: string) => ["conferences", conferenceId, "sessions"] as const,
  detail: (conferenceId: string, sessionId: string) =>
    ["conferences", conferenceId, "sessions", sessionId] as const,
};
