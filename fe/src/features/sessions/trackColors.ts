// trackColors.ts — màu của track: track thứ i (theo thứ tự tạo — BR28) dùng biến CSS --track-i.
// 5 màu sáng / tối khai ở theme/global.css (PROJECT.md mục 9); phiên không track trả null (màu xám).
import type { Track } from "./types";

// Tìm vị trí của track trong danh sách (thứ tự tạo) rồi lấy màu theo vị trí đó.
export function getTrackColor(tracks: Track[], trackId: string | null): string | null {
  if (trackId === null) {
    return null;
  }

  for (let index = 0; index < tracks.length; index++) {
    if (tracks[index].id === trackId) {
      return getTrackColorByIndex(index);
    }
  }

  return null;
}

// colorIndex đếm từ 0 (backend trả sẵn ở lời mời của diễn giả); biến CSS đếm từ 1.
export function getTrackColorByIndex(colorIndex: number): string {
  return `var(--track-${colorIndex + 1})`;
}
