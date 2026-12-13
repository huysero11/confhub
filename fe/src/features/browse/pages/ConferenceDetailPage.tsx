// ConferenceDetailPage.tsx — Chi tiết hội nghị (/conferences/:conferenceId, Shell B — UC11): đầu trang + 2 tab
// Chương trình / Giới thiệu; bấm phiên mở ngăn kéo chi tiết phiên. Khách xem được, không cần đăng nhập.
import { useState } from "react";
import { Breadcrumb, Flex, Tabs } from "antd";
import { useTranslation } from "react-i18next";
import { Link, useParams } from "react-router";
import { getConferenceName } from "@/features/conferences/conferenceName";
import { formatPlacementText } from "../programTimes";
import { ConferenceAbout } from "../components/ConferenceAbout";
import { ConferenceHeader } from "../components/ConferenceHeader";
import { ProgramList } from "../components/ProgramList";
import { PublicQueryFallback } from "../components/PublicQueryFallback";
import { PublicSessionDrawer } from "../components/PublicSessionDrawer";
import { usePublicConference, useProgram } from "../hooks/usePublicConference";

export function ConferenceDetailPage() {
  const { t, i18n } = useTranslation();
  const conferenceId = useParams().conferenceId ?? "";
  const conferenceQuery = usePublicConference(conferenceId);
  const programQuery = useProgram(conferenceId);
  const [openSessionId, setOpenSessionId] = useState<string | null>(null);
  const conference = conferenceQuery.data;
  const program = programQuery.data;

  if (!conference || !program) {
    return (
      <PublicQueryFallback
        error={conferenceQuery.error ?? programQuery.error}
        onRetry={() => {
          void conferenceQuery.refetch();
          void programQuery.refetch();
        }}
        notFoundTitle={t("browse.notFound")}
        backLabel={t("browse.backHome")}
        backPath="/"
      />
    );
  }

  // Giờ, phòng của phiên đang mở (BR77): chưa công bố → câu nhắc; công bố mà chưa xếp → "đang cập nhật".
  const openSession = program.sessions.find((session) => session.id === openSessionId);
  let timeText = program.isScheduled ? t("browse.timeUpdating") : t("browse.timeNote");
  if (openSession?.placement) {
    timeText = formatPlacementText(openSession.placement, program.days, i18n.language);
  }

  return (
    <Flex vertical gap="middle">
      <Breadcrumb
        items={[
          { title: <Link to="/">{t("browse.home")}</Link> },
          { title: getConferenceName(conference, i18n.language) },
        ]}
      />

      <ConferenceHeader conference={conference} />

      {/* Chương trình / Giới thiệu */}
      <Tabs
        items={[
          {
            key: "program",
            label: t("browse.program"),
            children: (
              <ProgramList
                conferenceId={conferenceId}
                program={program}
                onOpenSession={setOpenSessionId}
              />
            ),
          },
          {
            key: "about",
            label: t("browse.about"),
            children: <ConferenceAbout conference={conference} />,
          },
        ]}
      />

      <PublicSessionDrawer
        conferenceId={conferenceId}
        sessionId={openSessionId}
        timeText={timeText}
        onClose={() => setOpenSessionId(null)}
      />
    </Flex>
  );
}
