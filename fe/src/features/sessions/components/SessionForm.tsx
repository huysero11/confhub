// SessionForm.tsx — form thêm / sửa phiên trong ngăn kéo (UC08): tiêu đề, tóm tắt (vi + en),
// track, thời lượng, quy mô dự kiến. Có session → sửa (kèm nút Xóa phiên); không có → thêm.
import {
  Alert,
  App,
  Button,
  Col,
  Flex,
  Form,
  Input,
  InputNumber,
  Popconfirm,
  Row,
  Select,
  theme,
} from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useFormErrors, type FormErrorOptions } from "@/features/auth/hooks/useFormErrors";
import { toOptionalText } from "@/features/conferences/formValues";
import { useConferenceFormRules } from "@/features/conferences/hooks/useConferenceFormRules";
import { useAddSession, useDeleteSession, useUpdateSession } from "../hooks/useSessionMutations";
import { useSessionFormRules } from "../hooks/useSessionFormRules";
import { MAX_DURATION_MINUTES, MIN_DURATION_MINUTES } from "../sessionLimits";
import { getTrackName } from "../sessionText";
import { getTrackColor } from "../trackColors";
import type { SessionDetail, SessionRequest, Track } from "../types";
import { TrackTag } from "./TrackTag";

type SessionFields = {
  titleVi: string;
  titleEn: string;
  abstractVi?: string;
  abstractEn?: string;
  trackId?: string;
  durationMinutes: number;
  expectedSize?: number | null;
};

// Track không thuộc hội nghị → báo ở ô track.
const sessionErrorOptions: FormErrorOptions = {
  codeFields: { TrackNotInConference: "trackId" },
};

type SessionFormProps = {
  conferenceId: string;
  tracks: Track[];
  session?: SessionDetail;
  onCreated: (sessionId: string) => void;
  onDeleted: () => void;
};

export function SessionForm({
  conferenceId,
  tracks,
  session,
  onCreated,
  onDeleted,
}: SessionFormProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const { message } = App.useApp();
  const [form] = Form.useForm<SessionFields>();
  const addSession = useAddSession(conferenceId);
  const updateSession = useUpdateSession(conferenceId);
  const deleteSession = useDeleteSession(conferenceId);
  const conferenceRules = useConferenceFormRules();
  const sessionRules = useSessionFormRules();

  // Thêm hay sửa dùng chung form, chỉ khác mutation
  const mutation = session ? updateSession : addSession;
  const alertError = useFormErrors(form, mutation.error, sessionErrorOptions);

  // ---------- LƯU ----------

  function submit(fields: SessionFields) {
    if (mutation.isPending) {
      return;
    }

    const request = toSessionRequest(fields);

    if (session) {
      updateSession.mutate(
        { sessionId: session.id, request },
        { onSuccess: () => void message.success(t("sessions.saved")) },
      );
    } else {
      // Thêm xong: ngăn kéo chuyển sang sửa phiên vừa tạo để mời diễn giả ngay (UC08 bước 4)
      addSession.mutate(request, {
        onSuccess: (created) => {
          void message.success(t("sessions.created"));
          onCreated(created.id);
        },
      });
    }
  }

  // ---------- XÓA ----------

  function removeSession(sessionToRemove: SessionDetail) {
    deleteSession.mutate(sessionToRemove.id, {
      onSuccess: () => {
        void message.success(t("sessions.deleted"));
        onDeleted();
      },
      onError: (failure) => void message.error(getErrorMessage(t, failure)),
    });
  }

  return (
    <Form
      form={form}
      aria-label={session ? t("sessions.editTitle") : t("sessions.addTitle")}
      layout="vertical"
      initialValues={session ? toSessionFields(session) : { durationMinutes: 60 }}
      onFinish={submit}
      disabled={mutation.isPending}
    >
      {/* Lỗi không gắn được vào ô nào */}
      {alertError && (
        <Form.Item>
          <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />
        </Form.Item>
      )}

      {/* Tiêu đề 2 thứ tiếng (bắt buộc cả 2 — BR17) */}
      <Row gutter={token.marginMD}>
        <Col xs={24} md={12}>
          <Form.Item
            name="titleVi"
            label={t("sessions.fields.titleVi")}
            rules={conferenceRules.requiredTextRules(200)}
          >
            <Input placeholder={t("sessions.placeholders.titleVi")} />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item
            name="titleEn"
            label={t("sessions.fields.titleEn")}
            rules={conferenceRules.requiredTextRules(200)}
          >
            <Input placeholder={t("sessions.placeholders.titleEn")} />
          </Form.Item>
        </Col>
      </Row>

      {/* Tóm tắt 2 thứ tiếng (tùy chọn, nhập bản này thì phải nhập bản kia) */}
      <Row gutter={token.marginMD}>
        <Col xs={24} md={12}>
          <Form.Item
            name="abstractVi"
            label={t("sessions.fields.abstractVi")}
            dependencies={["abstractEn"]}
            rules={conferenceRules.descriptionRules("abstractEn")}
          >
            <Input.TextArea
              autoSize={{ minRows: 2, maxRows: 6 }}
              placeholder={t("sessions.placeholders.abstractVi")}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item
            name="abstractEn"
            label={t("sessions.fields.abstractEn")}
            dependencies={["abstractVi"]}
            rules={conferenceRules.descriptionRules("abstractVi")}
          >
            <Input.TextArea
              autoSize={{ minRows: 2, maxRows: 6 }}
              placeholder={t("sessions.placeholders.abstractEn")}
            />
          </Form.Item>
        </Col>
      </Row>

      {/* Track, thời lượng, quy mô */}
      <Row gutter={token.marginMD}>
        <Col xs={24} md={8}>
          <Form.Item name="trackId" label={t("sessions.fields.track")}>
            <Select
              allowClear
              placeholder={t("sessions.noTrack")}
              options={tracks.map((track) => ({
                value: track.id,
                label: (
                  <TrackTag color={getTrackColor(tracks, track.id)}>
                    {getTrackName(track, i18n.language)}
                  </TrackTag>
                ),
              }))}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={8}>
          <Form.Item
            name="durationMinutes"
            label={t("sessions.fields.duration")}
            extra={t("sessions.durationHint")}
            rules={sessionRules.durationRules}
          >
            <InputNumber
              min={MIN_DURATION_MINUTES}
              max={MAX_DURATION_MINUTES}
              step={15}
              precision={0}
              suffix={t("sessions.minuteUnit")}
              style={{ width: "100%" }}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={8}>
          <Form.Item
            name="expectedSize"
            label={t("sessions.fields.expectedSize")}
            extra={t("sessions.expectedSizeHint")}
            rules={sessionRules.expectedSizeRules}
          >
            <InputNumber precision={0} style={{ width: "100%" }} />
          </Form.Item>
        </Col>
      </Row>

      {/* Xóa (chỉ khi sửa) và lưu */}
      <Flex justify="space-between" gap="small" wrap>
        <div>
          {session && (
            <Popconfirm
              title={
                session.speakers.length > 0
                  ? t("sessions.deleteWithInvitations", { count: session.speakers.length })
                  : t("sessions.deleteTitle")
              }
              // BR61: vẫn cho xóa, chỉ báo trước số dấu quan tâm bị xóa theo
              description={
                session.interestCount > 0
                  ? t("sessions.deleteInterests", { count: session.interestCount })
                  : undefined
              }
              okText={t("common.delete")}
              cancelText={t("common.cancel")}
              okButtonProps={{ danger: true }}
              onConfirm={() => removeSession(session)}
            >
              <Button danger loading={deleteSession.isPending}>
                {t("sessions.delete")}
              </Button>
            </Popconfirm>
          )}
        </div>
        <Button type="primary" htmlType="submit" loading={mutation.isPending}>
          {t("common.save")}
        </Button>
      </Flex>
    </Form>
  );
}

// ---------- ĐỔI GIÁ TRỊ FORM ↔ API ----------

// Helper của submit (cùng file): cắt trắng; tóm tắt trống → null; không chọn track / quy mô → null.
function toSessionRequest(fields: SessionFields): SessionRequest {
  return {
    titleVi: fields.titleVi.trim(),
    titleEn: fields.titleEn.trim(),
    abstractVi: toOptionalText(fields.abstractVi),
    abstractEn: toOptionalText(fields.abstractEn),
    trackId: fields.trackId ?? null,
    durationMinutes: fields.durationMinutes,
    expectedSize: fields.expectedSize ?? null,
  };
}

// Helper của SessionForm (cùng file): dữ liệu API → giá trị ban đầu của form sửa.
function toSessionFields(session: SessionDetail): SessionFields {
  return {
    titleVi: session.titleVi,
    titleEn: session.titleEn,
    abstractVi: session.abstractVi ?? undefined,
    abstractEn: session.abstractEn ?? undefined,
    trackId: session.trackId ?? undefined,
    durationMinutes: session.durationMinutes,
    expectedSize: session.expectedSize,
  };
}
