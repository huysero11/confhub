// MySpeakingPage.tsx — trang Lời mời trình bày (/me/speaking, Shell B, cần đăng nhập — UC06):
// mỗi hội nghị một thẻ, nhận lời / từ chối / rút lui từng phiên; nhận lời mà chưa khai giờ rảnh thì
// nhắc kèm link sang màn khai (UC06 bước 5).
import { useState } from "react";
import { Alert, App, Button, Empty, Flex, Skeleton, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { Link } from "react-router";
import { PageHeader } from "@/components/PageHeader";
import { getErrorMessage } from "@/i18n/errorMessage";
import { getSessionTitle } from "@/features/sessions/sessionText";
import { ConferenceInvitationsCard } from "../components/ConferenceInvitationsCard";
import { useMyInvitations } from "../hooks/useMyInvitations";
import { useRespondInvitation } from "../hooks/useRespondInvitation";
import type { InvitationResponse, MyConferenceInvitations, MyInvitation } from "../types";

// Lời mời vừa nhận mà chưa khai giờ rảnh → hiện Alert nhắc (giữ cả lời mời để đổi ngôn ngữ tiêu đề).
type AcceptedReminder = {
  conferenceId: string;
  invitation: MyInvitation;
};

export function MySpeakingPage() {
  const { t, i18n } = useTranslation();
  const { message } = App.useApp();
  const invitationsQuery = useMyInvitations();
  const respondInvitation = useRespondInvitation();
  const [reminder, setReminder] = useState<AcceptedReminder | null>(null);
  const conferences = invitationsQuery.data;

  // ---------- PHẢN HỒI ----------

  function respond(
    conference: MyConferenceInvitations,
    invitation: MyInvitation,
    response: InvitationResponse,
  ) {
    respondInvitation.mutate(
      { conferenceId: conference.conferenceId, sessionId: invitation.sessionId, response },
      {
        onSuccess: (result) => {
          // Từ chối / rút lui đúng phiên đang được nhắc thì bỏ lời nhắc
          if (response === "Declined") {
            if (reminder?.invitation.sessionId === invitation.sessionId) {
              setReminder(null);
            }

            const doneText =
              invitation.myStatus === "Accepted" ? t("speaking.withdrawn") : t("speaking.declined");
            void message.success(doneText);
            return;
          }

          // Nhận lời: chưa khai thì nhắc khai giờ rảnh, đã khai thì chỉ báo đã nhận
          if (result.availabilityDeclared) {
            void message.success(t("speaking.accepted"));
          } else {
            setReminder({ conferenceId: conference.conferenceId, invitation });
          }
        },
        onError: (failure) => void message.error(getErrorMessage(t, failure)),
      },
    );
  }

  // Phiên đang gửi phản hồi → tắt nút của dòng đó
  const respondingSessionId = respondInvitation.isPending
    ? respondInvitation.variables.sessionId
    : null;

  return (
    <>
      <PageHeader title={t("speaking.title")} />

      {/* Đang tải / lỗi tải */}
      {!conferences && invitationsQuery.error ? (
        <Alert
          type="error"
          showIcon
          message={getErrorMessage(t, invitationsQuery.error)}
          action={
            <Button size="small" onClick={() => void invitationsQuery.refetch()}>
              {t("speaking.retry")}
            </Button>
          }
        />
      ) : null}
      {!conferences && !invitationsQuery.error && <Skeleton active />}

      {/* Chưa có lời mời nào */}
      {conferences?.length === 0 && (
        <Empty
          description={
            <Flex vertical>
              <Typography.Text strong>{t("speaking.emptyTitle")}</Typography.Text>
              <Typography.Text type="secondary">{t("speaking.emptySubtitle")}</Typography.Text>
            </Flex>
          }
        />
      )}

      {conferences && conferences.length > 0 && (
        <Flex vertical gap="middle">
          {/* Có hội nghị đã công bố lịch: giờ, phòng hiện ở mỗi phiên (BR85) */}
          {conferences.some((conference) => conference.isScheduled) && (
            <Alert type="info" showIcon message={t("speaking.publishedNote")} />
          )}

          {/* Nhắc khai giờ rảnh sau khi nhận lời */}
          {reminder && (
            <Alert
              type="success"
              showIcon
              closable
              onClose={() => setReminder(null)}
              message={t("speaking.acceptedReminder", {
                title: getSessionTitle(reminder.invitation, i18n.language),
              })}
              description={
                <Link to={`/me/speaking/${reminder.conferenceId}/availability`}>
                  {t("speaking.toAvailability")}
                </Link>
              }
            />
          )}

          {/* Mỗi hội nghị một thẻ */}
          {conferences.map((conference) => (
            <ConferenceInvitationsCard
              key={conference.conferenceId}
              conference={conference}
              respondingSessionId={respondingSessionId}
              onRespond={(invitation, response) => respond(conference, invitation, response)}
            />
          ))}
        </Flex>
      )}
    </>
  );
}
