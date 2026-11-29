// queryKeys.ts — khóa cache bảng diễn giả và giờ rảnh; nằm dưới ["conferences", id].
export const speakerKeys = {
  list: (conferenceId: string) => ["conferences", conferenceId, "speakers"] as const,
  availability: (conferenceId: string, speakerId: string) =>
    ["conferences", conferenceId, "speakers", speakerId, "availability"] as const,
};
