// PublicSessionDrawer.tsx — ngăn kéo chi tiết một phiên (UC11): track, thời lượng, tóm tắt, diễn giả đã nhận lời
// (tên, đơn vị, tiểu sử). Giờ và phòng chưa có tới khi BTC công bố chương trình (G5).
import { Alert, Avatar, Drawer, Flex, Skeleton, Tag, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { getSessionTitle, getTrackName } from "@/features/sessions/sessionText";
import { getTrackColorByIndex } from "@/features/sessions/trackColors";
import { getErrorMessage } from "@/i18n/errorMessage";
import { usePublicSession } from "../hooks/usePublicConference";

type PublicSessionDrawerProps = {
  conferenceId: string;
  // null → đóng
  sessionId: string | null;
  onClose: () => void;
};

// "Trần Long" → "TL"
function getInitials(fullName: string) {
  const words = fullName.trim().split(/\s+/);
  const first = words[0]?.charAt(0) ?? "";
  const last = words.length > 1 ? (words[words.length - 1]?.charAt(0) ?? "") : "";
  return (first + last).toUpperCase();
}

export function PublicSessionDrawer({
  conferenceId,
  sessionId,
  onClose,
}: PublicSessionDrawerProps) {
  const { t, i18n } = useTranslation();
  const sessionQuery = usePublicSession(conferenceId, sessionId);
  const session = sessionQuery.data;
  const isEnglish = i18n.language === "en";
  const sessionAbstract = session ? (isEnglish ? session.abstractEn : session.abstractVi) : null;

  return (
    <Drawer
      open={sessionId !== null}
      onClose={onClose}
      width={480}
      title={session ? getSessionTitle(session, i18n.language) : t("browse.sessionDetail")}
    >
      {/* Đang tải / lỗi */}
      {!session && sessionQuery.error && (
        <Alert type="error" showIcon message={getErrorMessage(t, sessionQuery.error)} />
      )}
      {!session && !sessionQuery.error && <Skeleton active />}

      {session && (
        <Flex vertical gap="middle">
          {/* Track · thời lượng */}
          <Flex align="center" gap="small" wrap>
            {session.track && (
              <Tag color={getTrackColorByIndex(session.track.colorIndex)}>
                {getTrackName(session.track, i18n.language)}
              </Tag>
            )}
            <Typography.Text type="secondary">
              {t("browse.minutes", { minutes: session.durationMinutes })}
            </Typography.Text>
          </Flex>

          {/* Tóm tắt */}
          <div>
            <Typography.Title level={5}>{t("browse.abstract")}</Typography.Title>
            <Typography.Paragraph
              style={{ margin: 0 }}
              type={sessionAbstract ? undefined : "secondary"}
            >
              {sessionAbstract ?? t("browse.noAbstract")}
            </Typography.Paragraph>
          </div>

          {/* Diễn giả */}
          <div>
            <Typography.Title level={5}>{t("browse.speakers")}</Typography.Title>
            {session.speakers.length === 0 && (
              <Typography.Text type="secondary">{t("browse.speakersPending")}</Typography.Text>
            )}
            <Flex vertical gap="middle">
              {session.speakers.map((speaker, index) => (
                <Flex key={index} gap="middle" align="flex-start">
                  <Avatar>{getInitials(speaker.fullName)}</Avatar>
                  <Flex vertical>
                    <Typography.Text strong>{speaker.fullName}</Typography.Text>
                    {speaker.organization && (
                      <Typography.Text type="secondary">{speaker.organization}</Typography.Text>
                    )}
                    {speaker.bio && <Typography.Text>{speaker.bio}</Typography.Text>}
                  </Flex>
                </Flex>
              ))}
            </Flex>
          </div>

          <Typography.Text type="secondary">{t("browse.timeNote")}</Typography.Text>
        </Flex>
      )}
    </Drawer>
  );
}
