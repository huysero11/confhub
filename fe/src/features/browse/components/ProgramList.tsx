// ProgramList.tsx — thẻ "Chương trình" của trang chi tiết (UC11, UC13): tìm theo tiêu đề, lọc track, danh sách
// phiên gom theo track. Người đã đăng ký thấy sao "Quan tâm" — bấm là lưu ngay (PUT …/interests).
// Bấm một phiên → mở ngăn kéo chi tiết phiên (onOpenSession).
import { useState } from "react";
import { Alert, App, Button, Card, Empty, Flex, Input, Tag, Typography, theme } from "antd";
import { StarFilled, StarOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { useUpdateInterests } from "@/features/attend/hooks/useRegistrationMutations";
import { getSessionTitle } from "@/features/sessions/sessionText";
import { getErrorMessage } from "@/i18n/errorMessage";
import { groupSessionsByTrack } from "../programGroups";
import type { Program, ProgramSession } from "../types";
import { TrackSwatch } from "./TrackSwatch";

type ProgramListProps = {
  conferenceId: string;
  program: Program;
  onOpenSession: (sessionId: string) => void;
};

const allTracksKey = "all";

export function ProgramList({ conferenceId, program, onOpenSession }: ProgramListProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const { message } = App.useApp();
  const updateInterests = useUpdateInterests(conferenceId);
  const [searchText, setSearchText] = useState("");
  const [selectedTrackKey, setSelectedTrackKey] = useState(allTracksKey);

  // null → khách / chưa đăng ký: không hiện sao
  const interestIds = program.myInterestSessionIds;
  const allGroups = groupSessionsByTrack(
    program,
    i18n.language,
    t("browse.otherTrack"),
    token.colorTextQuaternary,
  );

  // ---------- LỌC THEO TRACK VÀ TIÊU ĐỀ ----------

  const keyword = searchText.trim().toLowerCase();
  const visibleGroups = [];
  for (const group of allGroups) {
    if (selectedTrackKey !== allTracksKey && group.key !== selectedTrackKey) {
      continue;
    }

    const sessions = group.sessions.filter((session) =>
      getSessionTitle(session, i18n.language).toLowerCase().includes(keyword),
    );
    if (sessions.length > 0) {
      visibleGroups.push({ ...group, sessions });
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

  return (
    <Card title={t("browse.program")}>
      <Flex vertical gap="middle">
        {/* Tìm theo tiêu đề (lọc ngay khi gõ) */}
        <Input.Search
          allowClear
          placeholder={t("browse.searchSessions")}
          aria-label={t("browse.searchSessions")}
          onChange={(event) => setSearchText(event.target.value)}
          style={{ maxWidth: 320 }}
        />

        {/* Gợi ý theo người xem: khách / đã đăng ký còn sửa được / đã đóng đăng ký */}
        {interestIds === null && (
          <Alert type="info" showIcon message={t("browse.programHintGuest")} />
        )}
        {interestIds !== null && program.canEditInterests && (
          <Alert type="info" showIcon message={t("browse.programHintRegistered")} />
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
        {visibleGroups.length === 0 && (
          <Empty
            description={
              program.sessions.length === 0 ? t("browse.noSessions") : t("browse.noMatch")
            }
          />
        )}

        {/* Danh sách phiên theo track */}
        {visibleGroups.map((group) => (
          <Flex key={group.key} vertical gap="small">
            <Flex align="center" gap="small">
              <TrackSwatch color={group.color} />
              <Typography.Text strong>{group.name}</Typography.Text>
            </Flex>

            {group.sessions.map((session) => {
              const title = getSessionTitle(session, i18n.language);
              const isInterested = interestIds?.includes(session.id) ?? false;

              return (
                <Flex
                  key={session.id}
                  align="center"
                  gap="middle"
                  style={{
                    padding: token.paddingSM,
                    border: `${token.lineWidth}px ${token.lineType} ${token.colorBorderSecondary}`,
                    borderLeft: `${token.lineWidthBold * 2}px solid ${group.color}`,
                    borderRadius: token.borderRadius,
                  }}
                >
                  {/* Tiêu đề (mở chi tiết phiên), thời lượng · diễn giả */}
                  <Flex vertical flex={1} style={{ minWidth: 0 }}>
                    <Typography.Link onClick={() => onOpenSession(session.id)}>
                      {title}
                    </Typography.Link>
                    <Typography.Text type="secondary">
                      {t("browse.minutes", { minutes: session.durationMinutes })} ·{" "}
                      {getSpeakerText(session)}
                    </Typography.Text>
                  </Flex>

                  {/* Sao quan tâm (chỉ người đã đăng ký) */}
                  {interestIds !== null && (
                    <Button
                      type="text"
                      aria-pressed={isInterested}
                      aria-label={t("browse.interestToggle", { title })}
                      title={t("browse.interest")}
                      disabled={!program.canEditInterests || updateInterests.isPending}
                      icon={
                        isInterested ? (
                          <StarFilled style={{ color: token.colorPrimary }} />
                        ) : (
                          <StarOutlined />
                        )
                      }
                      onClick={() => toggleInterest(session.id)}
                    />
                  )}
                </Flex>
              );
            })}
          </Flex>
        ))}
      </Flex>
    </Card>
  );
}
