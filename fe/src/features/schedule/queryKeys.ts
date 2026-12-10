// queryKeys.ts — khóa cache của xếp lịch; nằm dưới khóa của hội nghị để invalidate ["conferences", id]
// (sửa phòng, ngày, phiên… ở các màn khác) cũng làm mới các bản lịch.
export const scheduleKeys = {
  versions: (conferenceId: string) => ["conferences", conferenceId, "schedule-versions"] as const,
  version: (conferenceId: string, versionId: string) =>
    ["conferences", conferenceId, "schedule-versions", versionId] as const,
  options: (conferenceId: string, versionId: string, sessionId: string) =>
    ["conferences", conferenceId, "schedule-versions", versionId, "options", sessionId] as const,
};
