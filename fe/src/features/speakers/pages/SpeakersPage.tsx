// SpeakersPage.tsx — trang Diễn giả (/manage/conferences/:conferenceId/speakers, cần Speaker.Manage):
// bảng mỗi dòng một cặp (diễn giả, phiên); ô diễn giả, giờ rảnh, nút "Giờ rảnh" gộp dọc qua các
// phiên của cùng một người. "Mời lại" cho lời mời đã từ chối; "Giờ rảnh" mở hộp sửa thay.
import { useState } from "react";
import { Alert, App, Button, Empty, Flex, Table, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { Link } from "react-router";
import { PageHeader } from "@/components/PageHeader";
import { getErrorMessage } from "@/i18n/errorMessage";
import { ConferenceQueryFallback } from "@/features/conferences/components/ConferenceQueryFallback";
import { getConferenceName } from "@/features/conferences/conferenceName";
import { useConference } from "@/features/conferences/hooks/useConference";
import { useConferenceIdParam } from "@/features/conferences/hooks/useConferenceIdParam";
import { getSessionTitle } from "@/features/sessions/sessionText";
import { AvailabilitySummary } from "../components/AvailabilitySummary";
import { InvitationStatusTag } from "../components/InvitationStatusTag";
import { SpeakerAvailabilityModal } from "../components/SpeakerAvailabilityModal";
import { useConferenceSpeakers } from "../hooks/useConferenceSpeakers";
import { useReinviteSpeaker } from "../hooks/useInvitationMutations";
import type { ConferenceSpeaker, SpeakerSession } from "../types";

// Một dòng của bảng = một cặp (diễn giả, phiên). rowSpan: số dòng ô gộp phủ (0 = bị dòng trên phủ).
type SpeakerRow = {
  key: string;
  speaker: ConferenceSpeaker;
  session: SpeakerSession;
  rowSpan: number;
};

export function SpeakersPage() {
  const { t, i18n } = useTranslation();
  const { message } = App.useApp();
  const conferenceId = useConferenceIdParam();
  const conferenceQuery = useConference(conferenceId);
  const speakersQuery = useConferenceSpeakers(conferenceId);
  const reinviteSpeaker = useReinviteSpeaker(conferenceId);
  const [editingSpeaker, setEditingSpeaker] = useState<ConferenceSpeaker | null>(null);
  const speakers = speakersQuery.data;

  if (!speakers) {
    return (
      <ConferenceQueryFallback
        error={speakersQuery.error}
        onRetry={() => void speakersQuery.refetch()}
      />
    );
  }

  // ---------- DÒNG BẢNG ----------

  // Dòng đầu của mỗi người phủ hết các phiên của người đó; các dòng sau rowSpan = 0 (ẩn ô).
  const rows: SpeakerRow[] = [];
  for (const speaker of speakers) {
    speaker.sessions.forEach((session, index) => {
      rows.push({
        key: `${speaker.speakerId}-${session.sessionId}`,
        speaker,
        session,
        rowSpan: index === 0 ? speaker.sessions.length : 0,
      });
    });
  }

  // ---------- MỜI LẠI ----------

  function reinvite(row: SpeakerRow) {
    reinviteSpeaker.mutate(
      { sessionId: row.session.sessionId, speakerId: row.speaker.speakerId },
      {
        onSuccess: () => void message.success(t("speakers.reinvited")),
        onError: (failure) => void message.error(getErrorMessage(t, failure)),
      },
    );
  }

  return (
    <>
      <PageHeader title={t("speakers.title")} />

      <Flex vertical gap="middle">
        <Alert type="info" showIcon message={t("speakers.hint")} />

        {/* Chưa mời ai */}
        {rows.length === 0 && (
          <Empty description={t("speakers.empty")}>
            <Link to={`/manage/conferences/${conferenceId}/sessions`}>
              {t("speakers.goToSessions")}
            </Link>
          </Empty>
        )}

        {/* Bảng diễn giả */}
        {rows.length > 0 && (
          <Table<SpeakerRow>
            rowKey="key"
            dataSource={rows}
            pagination={false}
            columns={[
              {
                // Họ tên, email, đơn vị (gộp dọc)
                key: "speaker",
                title: t("speakers.columns.speaker"),
                onCell: (row) => ({ rowSpan: row.rowSpan }),
                render: (_, row) => (
                  <Flex vertical>
                    <Typography.Text strong>{row.speaker.fullName}</Typography.Text>
                    <Typography.Text type="secondary">{row.speaker.email}</Typography.Text>
                    {row.speaker.organization && (
                      <Typography.Text type="secondary">{row.speaker.organization}</Typography.Text>
                    )}
                  </Flex>
                ),
              },
              {
                key: "session",
                title: t("speakers.columns.session"),
                render: (_, row) => getSessionTitle(row.session, i18n.language),
              },
              {
                // Trạng thái lời mời; đã từ chối → Mời lại
                key: "invitation",
                title: t("speakers.columns.invitation"),
                render: (_, row) => (
                  <Flex gap="small" align="center" wrap>
                    <InvitationStatusTag status={row.session.invitationStatus} />
                    {row.session.invitationStatus === "Declined" && (
                      <Button
                        size="small"
                        loading={reinviteSpeaker.isPending}
                        onClick={() => reinvite(row)}
                      >
                        {t("speakers.reinvite")}
                      </Button>
                    )}
                  </Flex>
                ),
              },
              {
                // Giờ rảnh (gộp dọc)
                key: "availability",
                title: t("speakers.columns.availability"),
                onCell: (row) => ({ rowSpan: row.rowSpan }),
                render: (_, row) => <AvailabilitySummary availability={row.speaker.availability} />,
              },
              {
                // Nút sửa thay giờ rảnh (gộp dọc)
                key: "actions",
                title: t("common.actions"),
                align: "right",
                onCell: (row) => ({ rowSpan: row.rowSpan }),
                render: (_, row) => (
                  <Button type="link" onClick={() => setEditingSpeaker(row.speaker)}>
                    {t("speakers.availabilityButton")}
                  </Button>
                ),
              },
            ]}
          />
        )}
      </Flex>

      {/* Hộp sửa thay giờ rảnh */}
      {editingSpeaker && (
        <SpeakerAvailabilityModal
          conferenceId={conferenceId}
          conferenceName={
            conferenceQuery.data ? getConferenceName(conferenceQuery.data, i18n.language) : ""
          }
          speaker={editingSpeaker}
          onClose={() => setEditingSpeaker(null)}
        />
      )}
    </>
  );
}
