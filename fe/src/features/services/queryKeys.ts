// queryKeys.ts — khóa cache dịch vụ; nằm dưới khóa của hội nghị để invalidate ["conferences", conferenceId]
// cũng làm mới danh mục và yêu cầu thiết bị.
export const serviceKeys = {
  items: (conferenceId: string) => ["conferences", conferenceId, "service-items"] as const,
  suppliers: (conferenceId: string) => ["conferences", conferenceId, "suppliers"] as const,
  equipmentRequests: (conferenceId: string) =>
    ["conferences", conferenceId, "equipment-requests"] as const,
};
