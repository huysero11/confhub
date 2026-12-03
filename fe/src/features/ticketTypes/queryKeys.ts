// queryKeys.ts — khóa cache loại vé; nằm dưới khóa của hội nghị để invalidate
// ["conferences", conferenceId] cũng làm mới loại vé.
export const ticketTypeKeys = {
  list: (conferenceId: string) => ["conferences", conferenceId, "ticket-types"] as const,
};
