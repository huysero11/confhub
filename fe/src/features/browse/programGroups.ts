// programGroups.ts — gom phiên của chương trình theo track (thứ tự tạo track), phiên không có track vào
// nhóm "Khác" ở cuối. Dùng chung cho danh sách chương trình và ô chọn phiên quan tâm.
import { getTrackName } from "@/features/sessions/sessionText";
import { getTrackColorByIndex } from "@/features/sessions/trackColors";
import type { Program, ProgramSession } from "./types";

export const otherGroupKey = "other";

export type SessionGroup = {
  // Id track, hoặc otherGroupKey
  key: string;
  name: string;
  color: string;
  sessions: ProgramSession[];
};

export function groupSessionsByTrack(
  program: Program,
  language: string,
  otherName: string,
  otherColor: string,
): SessionGroup[] {
  const groups: SessionGroup[] = [];
  for (const track of program.tracks) {
    groups.push({
      key: track.id,
      name: getTrackName(track, language),
      color: getTrackColorByIndex(track.colorIndex),
      sessions: [],
    });
  }
  const otherGroup: SessionGroup = {
    key: otherGroupKey,
    name: otherName,
    color: otherColor,
    sessions: [],
  };

  for (const session of program.sessions) {
    const group = groups.find((candidate) => candidate.key === session.trackId) ?? otherGroup;
    group.sessions.push(session);
  }
  groups.push(otherGroup);

  // Bỏ nhóm không có phiên (track chưa có phiên, không có phiên "Khác")
  const nonEmptyGroups: SessionGroup[] = [];
  for (const group of groups) {
    if (group.sessions.length > 0) {
      nonEmptyGroups.push(group);
    }
  }

  return nonEmptyGroups;
}
