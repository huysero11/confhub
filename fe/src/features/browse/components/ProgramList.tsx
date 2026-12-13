// ProgramList.tsx — thẻ "Chương trình" của trang chi tiết (UC11, UC13, BR77): tìm theo tiêu đề, lọc track; đã công
// bố thì xem theo ngày (mặc định) hoặc theo track, chưa công bố chỉ theo track. Người đã đăng ký thấy sao "Quan tâm"
// — bấm là lưu ngay (PUT …/interests); phiên trùng giờ với phiên đã chọn có nhãn vàng (BR84).
// Bấm một phiên → mở ngăn kéo chi tiết phiên (onOpenSession).
import { useState } from "react";
import { Alert, App, Card, Empty, Flex, Input, Segmented, Tag, Typography, theme } from "antd";
import { useTranslation } from "react-i18next";
import { Link } from "react-router";
import { useUpdateInterests } from "@/features/attend/hooks/useRegistrationMutations";
import { getSessionTitle } from "@/features/sessions/sessionText";
import { getErrorMessage } from "@/i18n/errorMessage";
import { groupSessionsByTrack } from "../programGroups";
import {
  formatPlacementText,
  formatTimeRange,
  getConflictingSessionIds,
  sortByPlacement,
} from "../programTimes";
import type { Program, ProgramSession } from "../types";
import { ProgramByDay } from "./ProgramByDay";
import { ProgramSessionCard } from "./ProgramSessionCard";
import { TrackSwatch } from "./TrackSwatch";

type ProgramListProps = {
  conferenceId: string;
  program: Program;
  onOpenSession: (sessionId: string) => void;
};

type ViewMode = "day" | "track";

const allTracksKey = "all";

export function ProgramList({ conferenceId, program, onOpenSession }: ProgramListProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const { message } = App.useApp();
  const updateInterests = useUpdateInterests(conferenceId);
  const [searchText, setSearchText] = useState("");
  const [selectedTrackKey, setSelectedTrackKey] = useState(allTracksKey);
  const [viewMode, setViewMode] = useState<ViewMode>("day");

  // null → khách / chưa đăng ký: không hiện sao
  const interestIds = program.myInterestSessionIds;
  const isByDay = program.isScheduled && viewMode === "day";
  const conflictingIds = getConflictingSessionIds(program, interestIds ?? []);
  const allGroups = groupSessionsByTrack(
    program,
    i18n.language,
    t("browse.otherTrack"),
    token.colorTextQuaternary,
  );

  // ---------- LỌC THEO TRACK VÀ TIÊU ĐỀ ----------

  const keyword = searchText.trim().toLowerCase();
  const visibleGroups = [];
  const visibleSessions: ProgramSession[] = [];
  const trackColors = new Map<string, string>();
  for (const group of allGroups) {
    if (selectedTrackKey !== allTracksKey && group.key !== selectedTrackKey) {
      continue;
    }

    const matchedSessions = group.sessions.filter((session) =>
      getSessionTitle(session, i18n.language).toLowerCase().includes(keyword),
    );
    const sessions = sortByPlacement(matchedSessions, program.days);
    if (sessions.length > 0) {
      visibleGroups.push({ ...group, sessions });
    }

    for (const session of sessions) {
      visibleSessions.push(session);
      trackColors.set(session.id, group.color);
    }
  }

  // ---------- SAO QUAN TÂM ----------

  function toggleInterest(sessionId: string) {
    if (!interestIds) {
      return;
    }

    const nextIds = interestIds.filter((id) => id !== sessionId);
    if (!interestIds.includes(sessionId)) {
      nextIds.push(sessionId);
    }

    updateInterests.mutate(nextIds, {
      onError: (error) => void message.error(getErrorMessage(t, error)),
    });
  }

  // ---------- THẺ PHIÊN ----------

  function getSpeakerText(session: ProgramSession) {
    if (session.speakers.length === 0) {
      return t("browse.speakersPending");
    }

    const names: string[] = [];
    for (const speaker of session.speakers) {
      names.push(
        speaker.organization ? `${speaker.fullName} (${speaker.organization})` : speaker.fullName,
      );
    }
    return names.join(", ");
  }

  // Dòng phụ: "09:00–10:00 · P101 · diễn giả" (theo ngày), thêm ngày khi xem theo track; chưa có giờ thì thời lượng.
  function getMetaText(session: ProgramSession) {
    let timeText = t("browse.minutes", { minutes: session.durationMinutes });
    if (session.placement && isByDay) {
      timeText = `${formatTimeRange(session.placement.startTime, session.placement.endTime)} · ${session.placement.roomName}`;
    } else if (session.placement) {
      timeText = formatPlacementText(session.placement, program.days, i18n.language);
    }

    return `${timeText} · ${getSpeakerText(session)}`;
  }

  function renderSession(session: ProgramSession) {
    return (
      <ProgramSessionCard
        session={session}
        trackColor={trackColors.get(session.id) ?? token.colorTextQuaternary}
        metaText={getMetaText(session)}
        isInterested={interestIds ? interestIds.includes(session.id) : null}
        canToggleInterest={program.canEditInterests && !updateInterests.isPending}
        hasConflict={conflictingIds.has(session.id)}
        onToggleInterest={() => toggleInterest(session.id)}
        onOpen={() => onOpenSession(session.id)}
      />
    );
  }

  return (
    <Card title={t("browse.program")}>
      <Flex vertical gap="middle">
        {/* Tìm theo tiêu đề (lọc ngay khi gõ), cách xem (đã công bố), link lịch của tôi */}
        <Flex gap="middle" align="center" wrap>
          <Input.Search
            allowClear
            placeholder={t("browse.searchSessions")}
            aria-label={t("browse.searchSessions")}
            onChange={(event) => setSearchText(event.target.value)}
            style={{ maxWidth: 320 }}
          />
          {program.isScheduled && (
            <Segmented<ViewMode>
              value={viewMode}
              onChange={setViewMode}
              options={[
                { value: "day", label: t("browse.byDay") },
                { value: "track", label: t("browse.byTrack") },
              ]}
            />
          )}
          {interestIds !== null && (
            <Link to={`/me/registrations/${conferenceId}/agenda`}>{t("browse.myAgenda")}</Link>
          )}
        </Flex>

        {/* Gợi ý theo người xem: khách / đã đăng ký còn sửa được / đã khóa */}
        {interestIds === null && (
          <Alert
            type="info"
            showIcon
            message={
              program.isScheduled
                ? t("browse.programHintGuestScheduled")
                : t("browse.programHintGuest")
            }
          />
        )}
        {interestIds !== null && program.canEditInterests && (
          <Alert
            type="info"
            showIcon
            message={
              program.isScheduled
                ? t("browse.programHintScheduled")
                : t("browse.programHintRegistered")
            }
          />
        )}
        {interestIds !== null && !program.canEditInterests && (
          <Alert type="warning" showIcon message={t("browse.programHintLocked")} />
        )}

        {/* Lọc theo track */}
        {allGroups.length > 1 && (
          <Flex gap="small" wrap>
            <Tag.CheckableTag
              checked={selectedTrackKey === allTracksKey}
              onChange={() => setSelectedTrackKey(allTracksKey)}
            >
              {t("browse.allTracks")}
            </Tag.CheckableTag>
            {allGroups.map((group) => (
              <Tag.CheckableTag
                key={group.key}
                checked={selectedTrackKey === group.key}
                onChange={() => setSelectedTrackKey(group.key)}
              >
                <Flex align="center" gap="small">
                  <TrackSwatch color={group.color} />
                  {group.name}
                </Flex>
              </Tag.CheckableTag>
            ))}
          </Flex>
        )}

        {/* Không có phiên / không khớp tìm kiếm */}
        {visibleSessions.length === 0 && (
          <Empty
            description={
              program.sessions.length === 0 ? t("browse.noSessions") : t("browse.noMatch")
            }
          />
        )}

        {/* Theo ngày (đã công bố) */}
        {isByDay && visibleSessions.length > 0 && (
          <ProgramByDay
            days={program.days}
            sessions={visibleSessions}
            renderSession={renderSession}
          />
        )}

        {/* Theo track */}
        {!isByDay &&
          visibleGroups.map((group) => (
            <Flex key={group.key} vertical gap="small">
              <Flex align="center" gap="small">
                <TrackSwatch color={group.color} />
                <Typography.Text strong>{group.name}</Typography.Text>
              </Flex>
              {group.sessions.map((session) => (
                <div key={session.id}>{renderSession(session)}</div>
              ))}
            </Flex>
          ))}
      </Flex>
    </Card>
  );
}
