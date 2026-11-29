// SessionSpeakers.tsx — phần "Diễn giả (x/5)" trong ngăn kéo phiên (UC05): danh sách người được mời
// (trạng thái, Mời lại khi đã từ chối, Gỡ) và ô mời bằng email.
import {
  Alert,
  App,
  Avatar,
  Button,
  Flex,
  Form,
  Input,
  List,
  Popconfirm,
  Space,
  Typography,
} from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useFormErrors, type FormErrorOptions } from "@/features/auth/hooks/useFormErrors";
import { MAX_SPEAKERS_PER_SESSION } from "@/features/sessions/sessionLimits";
import type { SessionDetail, SessionSpeakerDetail } from "@/features/sessions/types";
import {
  useInviteSpeaker,
  useReinviteSpeaker,
  useRemoveSpeaker,
} from "../hooks/useInvitationMutations";
import { InvitationStatusTag } from "./InvitationStatusTag";

type InviteFields = {
  email: string;
};

// Lỗi mời (422 / 409) hiện ngay dưới ô email.
const inviteErrorOptions: FormErrorOptions = {
  codeFields: {
    SpeakerAccountNotFound: "email",
    SpeakerAlreadyInvited: "email",
    TooManySpeakers: "email",
  },
};

type SessionSpeakersProps = {
  conferenceId: string;
  session: SessionDetail;
};

export function SessionSpeakers({ conferenceId, session }: SessionSpeakersProps) {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const [form] = Form.useForm<InviteFields>();
  const inviteSpeaker = useInviteSpeaker(conferenceId, session.id);
  const reinviteSpeaker = useReinviteSpeaker(conferenceId);
  const removeSpeaker = useRemoveSpeaker(conferenceId);
  const alertError = useFormErrors(form, inviteSpeaker.error, inviteErrorOptions);
  const isFull = session.speakers.length >= MAX_SPEAKERS_PER_SESSION;

  // ---------- MỜI ----------

  function invite(fields: InviteFields) {
    if (inviteSpeaker.isPending) {
      return;
    }

    inviteSpeaker.mutate(fields.email.trim(), {
      onSuccess: () => {
        form.resetFields();
        void message.success(t("speakers.invited"));
      },
    });
  }

  // ---------- MỜI LẠI, GỠ ----------

  // Thao tác trên một người: báo kết quả bằng message (không có form để gắn lỗi).
  function reinvite(speaker: SessionSpeakerDetail) {
    reinviteSpeaker.mutate(
      { sessionId: session.id, speakerId: speaker.speakerId },
      {
        onSuccess: () => void message.success(t("speakers.reinvited")),
        onError: (failure) => void message.error(getErrorMessage(t, failure)),
      },
    );
  }

  async function remove(speaker: SessionSpeakerDetail) {
    try {
      await removeSpeaker.mutateAsync({ sessionId: session.id, speakerId: speaker.speakerId });
      void message.success(t("speakers.removed"));
    } catch (failure) {
      void message.error(getErrorMessage(t, failure));
    }
  }

  // Nút trên mỗi dòng: Mời lại (chỉ khi đã từ chối) + Gỡ (luôn hỏi xác nhận)
  function getSpeakerActions(speaker: SessionSpeakerDetail) {
    const actions = [];

    if (speaker.invitationStatus === "Declined") {
      actions.push(
        <Button
          key="reinvite"
          size="small"
          loading={reinviteSpeaker.isPending}
          onClick={() => reinvite(speaker)}
        >
          {t("speakers.reinvite")}
        </Button>,
      );
    }

    actions.push(
      <Popconfirm
        key="remove"
        title={
          speaker.invitationStatus === "Accepted"
            ? t("speakers.removeAcceptedTitle", { name: speaker.fullName })
            : t("speakers.removeTitle", { name: speaker.fullName })
        }
        okText={t("speakers.remove")}
        cancelText={t("common.cancel")}
        okButtonProps={{ danger: true }}
        onConfirm={() => remove(speaker)}
      >
        <Button type="link" danger>
          {t("speakers.remove")}
        </Button>
      </Popconfirm>,
    );

    return actions;
  }

  return (
    <Flex vertical gap="middle">
      <Typography.Title level={5} style={{ margin: 0 }}>
        {t("speakers.sessionSection", {
          current: session.speakers.length,
          max: MAX_SPEAKERS_PER_SESSION,
        })}
      </Typography.Title>

      {/* Danh sách người được mời */}
      {session.speakers.length > 0 && (
        <List
          dataSource={session.speakers}
          renderItem={(speaker) => (
            <List.Item actions={getSpeakerActions(speaker)}>
              <List.Item.Meta
                avatar={<Avatar>{getInitials(speaker.fullName)}</Avatar>}
                title={
                  <Space size="small" wrap>
                    {speaker.fullName}
                    <InvitationStatusTag status={speaker.invitationStatus} />
                  </Space>
                }
                description={[speaker.email, speaker.organization].filter(Boolean).join(" · ")}
              />
            </List.Item>
          )}
        />
      )}

      {/* Mời bằng email */}
      <Form
        form={form}
        aria-label={t("speakers.invite")}
        onFinish={invite}
        disabled={inviteSpeaker.isPending || isFull}
      >
        {alertError && (
          <Form.Item>
            <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />
          </Form.Item>
        )}
        <Flex gap="small" align="flex-start">
          <Form.Item
            name="email"
            style={{ flex: 1 }}
            extra={isFull ? t("speakers.full") : t("speakers.inviteHint")}
            rules={[
              { required: true, whitespace: true, message: t("validation.NotEmptyValidator") },
              {
                type: "email",
                max: 256,
                transform: (email: string | undefined) => email?.trim(),
                message: t("validation.email"),
              },
            ]}
          >
            <Input
              type="email"
              aria-label={t("speakers.emailLabel")}
              placeholder={t("speakers.emailPlaceholder")}
            />
          </Form.Item>
          <Button type="primary" htmlType="submit" loading={inviteSpeaker.isPending}>
            {t("speakers.invite")}
          </Button>
        </Flex>
      </Form>
    </Flex>
  );
}

// ---------- CHỮ VIẾT TẮT ----------

// Helper của SessionSpeakers (cùng file): chữ đầu của từ đầu và từ cuối ("Trần Long" → "TL").
function getInitials(fullName: string) {
  const words = fullName.trim().split(/\s+/u);
  const first = words[0]?.charAt(0) ?? "";
  const last = words.length > 1 ? words[words.length - 1].charAt(0) : "";

  return (first + last).toUpperCase();
}
