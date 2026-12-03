// SessionTable.tsx — bảng phiên: vạch màu track + tiêu đề + cảnh báo · thời lượng · quy mô · số người quan
// tâm (G4) · diễn giả kèm ký hiệu trạng thái lời mời. Bấm một dòng → báo trang mở ngăn kéo sửa phiên.
import { Flex, Table, Typography, theme } from "antd";
import { useTranslation } from "react-i18next";
import { getSessionTitle } from "../sessionText";
import { getTrackColor } from "../trackColors";
import type { InvitationStatus, SessionListItem, Track } from "../types";
import { SessionWarnings } from "./SessionWarnings";

// Ký hiệu trạng thái lời mời cạnh tên diễn giả (chú thích dưới bảng).
const invitationSymbols: Record<InvitationStatus, string> = {
  Accepted: "✓",
  Pending: "…",
  Declined: "✗",
};

// Cột ngắn (thời lượng, quy mô) không xuống dòng giữa chữ.
const noWrap = { whiteSpace: "nowrap" } as const;

type SessionTableProps = {
  sessions: SessionListItem[];
  tracks: Track[];
  largestCapacity: number | null;
  emptyText: string;
  onOpen: (session: SessionListItem) => void;
};

export function SessionTable({
  sessions,
  tracks,
  largestCapacity,
  emptyText,
  onOpen,
}: SessionTableProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();

  return (
    <Table<SessionListItem>
      rowKey="id"
      dataSource={sessions}
      pagination={false}
      locale={{ emptyText }}
      onRow={(session) => ({ onClick: () => onOpen(session), style: { cursor: "pointer" } })}
      columns={[
        {
          // Vạch màu track (không track → xám) + tiêu đề + cảnh báo
          key: "title",
          title: t("sessions.columns.title"),
          render: (_, session) => (
            <Flex
              vertical
              gap="small"
              style={{
                borderInlineStart: `${token.lineWidthBold * 2}px solid ${
                  getTrackColor(tracks, session.trackId) ?? token.colorTextQuaternary
                }`,
                paddingInlineStart: token.paddingSM,
              }}
            >
              <Typography.Text strong>{getSessionTitle(session, i18n.language)}</Typography.Text>
              <SessionWarnings session={session} largestCapacity={largestCapacity} />
            </Flex>
          ),
        },
        {
          key: "duration",
          title: t("sessions.columns.duration"),
          onHeaderCell: () => ({ style: noWrap }),
          onCell: () => ({ style: noWrap }),
          render: (_, session) => t("sessions.minutes", { minutes: session.durationMinutes }),
        },
        {
          // Để trống → thuật toán tự ước lượng
          key: "size",
          title: t("sessions.columns.size"),
          onHeaderCell: () => ({ style: noWrap }),
          onCell: () => ({ style: noWrap }),
          render: (_, session) =>
            session.expectedSize ?? (
              <Typography.Text type="secondary">{t("sessions.estimated")}</Typography.Text>
            ),
        },
        {
          key: "interest",
          title: t("sessions.columns.interest"),
          dataIndex: "interestCount",
          align: "right",
        },
        {
          key: "speakers",
          title: t("sessions.columns.speakers"),
          render: (_, session) =>
            session.speakers.length === 0 ? (
              <Typography.Text type="secondary">—</Typography.Text>
            ) : (
              <Flex vertical>
                {session.speakers.map((speaker) => (
                  <Typography.Text key={speaker.speakerId}>
                    {speaker.fullName} {invitationSymbols[speaker.invitationStatus]}
                  </Typography.Text>
                ))}
              </Flex>
            ),
        },
      ]}
    />
  );
}
