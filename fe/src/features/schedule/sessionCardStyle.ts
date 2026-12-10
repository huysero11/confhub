// sessionCardStyle.ts — kiểu chung của thẻ phiên (khối trên lưới, thẻ đang kéo, thẻ ở cột chưa xếp):
// nền nhạt cùng màu track, viền trái đậm (đặc tả mục 13).
import type { CSSProperties } from "react";

export function getSessionCardStyle(
  trackColor: string,
  backgroundColor: string,
  borderColor: string,
): CSSProperties {
  return {
    boxSizing: "border-box",
    overflow: "hidden",
    padding: "2px 6px",
    borderRadius: 6,
    border: `1px solid ${borderColor}`,
    borderLeft: `4px solid ${trackColor}`,
    background: `color-mix(in srgb, ${trackColor} 14%, ${backgroundColor})`,
  };
}
