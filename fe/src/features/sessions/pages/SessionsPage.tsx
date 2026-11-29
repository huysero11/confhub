// SessionsPage.tsx — trang Phiên (/manage/conferences/:conferenceId/sessions, cần Session.Manage):
// thanh track, lọc theo track + tìm theo tiêu đề, bảng phiên kèm cảnh báo; giữ trạng thái hộp
// track và ngăn kéo phiên.
import { useState } from "react";
import { Button, Flex, Input, Segmented, Typography, theme } from "antd";
import { PlusOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { PageHeader } from "@/components/PageHeader";
import { ConferenceQueryFallback } from "@/features/conferences/components/ConferenceQueryFallback";
import { useConferenceIdParam } from "@/features/conferences/hooks/useConferenceIdParam";
import { useRooms } from "@/features/rooms/hooks/useRooms";
import { SessionDrawer } from "../components/SessionDrawer";
import { SessionTable } from "../components/SessionTable";
import { TrackBar } from "../components/TrackBar";
import { TrackFormModal } from "../components/TrackFormModal";
import { useSessions } from "../hooks/useSessions";
import { useTracks } from "../hooks/useTracks";
import { getSessionTitle, getTrackName } from "../sessionText";
import type { SessionListItem, Track } from "../types";

// Hộp track đang mở: thêm (track rỗng) hoặc sửa; ngăn kéo: thêm (sessionId rỗng) hoặc sửa.
type TrackModalState = { track?: Track };
type SessionDrawerState = { sessionId?: string };

const ALL_TRACKS = "all";

export function SessionsPage() {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();

  const conferenceId = useConferenceIdParam();
  const tracksQuery = useTracks(conferenceId);
  const sessionsQuery = useSessions(conferenceId);
  const roomsQuery = useRooms(conferenceId);

  const [trackFilter, setTrackFilter] = useState(ALL_TRACKS);
  const [searchText, setSearchText] = useState("");
  const [trackModal, setTrackModal] = useState<TrackModalState | null>(null);
  const [sessionDrawer, setSessionDrawer] = useState<SessionDrawerState | null>(null);

  const tracks = tracksQuery.data;
  const sessions = sessionsQuery.data;

  if (!tracks || !sessions) {
    const error = tracksQuery.error ?? sessionsQuery.error;

    return (
      <ConferenceQueryFallback
        error={error}
        onRetry={() => {
          void tracksQuery.refetch();
          void sessionsQuery.refetch();
        }}
      />
    );
  }

  // ---------- LỌC ----------

  // Lọc trên dữ liệu đã tải (không gọi API): theo track, rồi theo tiêu đề đang hiện.
  const keyword = searchText.trim().toLowerCase();
  const visibleSessions: SessionListItem[] = [];
  for (const session of sessions) {
    const isTrackMatched = trackFilter === ALL_TRACKS || session.trackId === trackFilter;
    const isTitleMatched = getSessionTitle(session, i18n.language).toLowerCase().includes(keyword);

    if (isTrackMatched && isTitleMatched) {
      visibleSessions.push(session);
    }
  }

  // Sức chứa phòng lớn nhất (backend trả phòng theo sức chứa giảm dần) cho câu cảnh báo quy mô.
  const rooms = roomsQuery.data ?? [];
  const largestCapacity = rooms.length > 0 ? rooms[0].capacity : null;

  return (
    <>
      <PageHeader
        title={t("sessions.title")}
        extra={
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setSessionDrawer({})}>
            {t("sessions.add")}
          </Button>
        }
      />

      <Flex vertical gap="middle">
        {/* Track */}
        <TrackBar
          tracks={tracks}
          onAdd={() => setTrackModal({})}
          onEdit={(track) => setTrackModal({ track })}
        />

        {/* Lọc theo track, tìm theo tiêu đề */}
        <Flex gap="middle" wrap align="center">
          <Segmented
            value={trackFilter}
            onChange={(value) => setTrackFilter(value)}
            options={[
              { value: ALL_TRACKS, label: t("sessions.all") },
              ...tracks.map((track) => ({
                value: track.id,
                label: getTrackName(track, i18n.language),
              })),
            ]}
          />
          <Input.Search
            allowClear
            aria-label={t("sessions.search")}
            placeholder={t("sessions.search")}
            value={searchText}
            onChange={(event) => setSearchText(event.target.value)}
            style={{ maxWidth: token.screenXS / 2 }}
          />
        </Flex>

        {/* Bảng phiên */}
        <SessionTable
          sessions={visibleSessions}
          tracks={tracks}
          largestCapacity={largestCapacity}
          emptyText={sessions.length === 0 ? t("sessions.empty") : t("sessions.noMatch")}
          onOpen={(session) => setSessionDrawer({ sessionId: session.id })}
        />
        <Typography.Text type="secondary">{t("sessions.legend")}</Typography.Text>
      </Flex>

      {/* Hộp thêm / sửa track */}
      {trackModal && (
        <TrackFormModal
          conferenceId={conferenceId}
          track={trackModal.track}
          onClose={() => setTrackModal(null)}
        />
      )}

      {/* Ngăn kéo thêm / sửa phiên */}
      {sessionDrawer && (
        <SessionDrawer
          conferenceId={conferenceId}
          sessionId={sessionDrawer.sessionId}
          tracks={tracks}
          onCreated={(sessionId) => setSessionDrawer({ sessionId })}
          onClose={() => setSessionDrawer(null)}
        />
      )}
    </>
  );
}
