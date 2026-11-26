// queryKeys.ts — khóa cache phòng; nằm dưới khóa của hội nghị để invalidate khóa cha
// ["conferences"] cũng làm mới phòng.
export const roomKeys = {
  list: (conferenceId: string) => ["conferences", conferenceId, "rooms"] as const,
};
