// TrackTag.tsx — nhãn tên track viền + chữ theo màu track (đọc được cả nền sáng lẫn tối).
// color null (phiên không có track) → nhãn xám mặc định của antd.
import type { ReactNode } from "react";
import { Tag } from "antd";

type TrackTagProps = {
  color: string | null;
  children: ReactNode;
};

export function TrackTag({ color, children }: TrackTagProps) {
  if (!color) {
    return <Tag>{children}</Tag>;
  }

  return <Tag style={{ color, borderColor: color, background: "transparent" }}>{children}</Tag>;
}
