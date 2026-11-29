// trackColors.ts — màu của track: track thứ i (theo thứ tự tạo — BR28) dùng biến CSS --track-i.
// 5 màu sáng / tối khai ở theme/global.css (PROJECT.md mục 9); phiên không track trả null (màu xám).
import type { Track } from "./types";

export function getTrackColor(tracks: Track[], trackId: string | null): string | null {
  if (trackId === null) {
    return null;
  }

  for (let index = 0; index < tracks.length; index++) {
    if (tracks[index].id === trackId) {
      return `var(--track-${index + 1})`;
    }
  }

  return null;
}
