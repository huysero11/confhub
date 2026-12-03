// TrackSwatch.tsx — ô vuông nhỏ màu track cạnh tên track (chương trình, chọn phiên quan tâm).
import { theme } from "antd";

type TrackSwatchProps = {
  color: string;
};

export function TrackSwatch({ color }: TrackSwatchProps) {
  const { token } = theme.useToken();

  return (
    <span
      aria-hidden
      style={{
        display: "inline-block",
        flexShrink: 0,
        width: token.sizeXS,
        height: token.sizeXS,
        borderRadius: token.borderRadiusXS,
        background: color,
      }}
    />
  );
}
