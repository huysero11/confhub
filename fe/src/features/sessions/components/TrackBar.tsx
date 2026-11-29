// TrackBar.tsx — thanh track đầu màn Phiên: "Track (3/5):", chip từng track (bấm ✎ để sửa / xóa),
// nút "+ Track" (đủ 5 thì tắt — BR28) và ghi chú phiên không có track hiện màu xám.
import { Button, Flex, Tooltip, Typography } from "antd";
import { EditOutlined, PlusOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { MAX_TRACKS } from "../sessionLimits";
import { getTrackName } from "../sessionText";
import { getTrackColor } from "../trackColors";
import type { Track } from "../types";
import { TrackTag } from "./TrackTag";

type TrackBarProps = {
  tracks: Track[];
  onAdd: () => void;
  onEdit: (track: Track) => void;
};

export function TrackBar({ tracks, onAdd, onEdit }: TrackBarProps) {
  const { t, i18n } = useTranslation();
  const isFull = tracks.length >= MAX_TRACKS;

  // Nút thêm: đủ 5 track thì tắt kèm giải thích
  const addButton = (
    <Button size="small" type="dashed" icon={<PlusOutlined />} disabled={isFull} onClick={onAdd}>
      {t("tracks.add")}
    </Button>
  );

  return (
    <Flex vertical gap="small">
      <Flex align="center" gap="small" wrap>
        <Typography.Text strong>
          {t("tracks.label", { current: tracks.length, max: MAX_TRACKS })}
        </Typography.Text>

        {/* Chip từng track (theo thứ tự tạo = thứ tự màu) */}
        {tracks.map((track) => {
          const name = getTrackName(track, i18n.language);

          return (
            <TrackTag key={track.id} color={getTrackColor(tracks, track.id)}>
              {name}
              <Button
                type="text"
                size="small"
                icon={<EditOutlined />}
                aria-label={t("tracks.editNamed", { name })}
                onClick={() => onEdit(track)}
              />
            </TrackTag>
          );
        })}

        {isFull ? <Tooltip title={t("tracks.maxReached")}>{addButton}</Tooltip> : addButton}
      </Flex>
      <Typography.Text type="secondary">{t("tracks.hint")}</Typography.Text>
    </Flex>
  );
}
