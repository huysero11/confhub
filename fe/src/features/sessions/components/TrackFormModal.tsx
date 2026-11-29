// TrackFormModal.tsx — hộp thêm / sửa track: tên tiếng Việt + tiếng Anh (bắt buộc cả 2 — BR17).
// Có track → sửa, kèm nút "Xóa track" (track đang có phiên thì backend chặn — TrackInUse).
// Trang chỉ vẽ hộp khi đang mở, đóng là gỡ hẳn → mỗi lần mở là form và lỗi mới.
import { Alert, App, Button, Flex, Form, Input, Modal, Popconfirm, Space } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useFormErrors, type FormErrorOptions } from "@/features/auth/hooks/useFormErrors";
import { useConferenceFormRules } from "@/features/conferences/hooks/useConferenceFormRules";
import { useAddTrack, useDeleteTrack, useUpdateTrack } from "../hooks/useTrackMutations";
import { getTrackName } from "../sessionText";
import type { Track, TrackRequest } from "../types";

// Trùng tên (409) → báo dưới ô tên tiếng Việt (backend so tên tiếng Việt — BR28).
const trackErrorOptions: FormErrorOptions = {
  codeFields: { TrackNameTaken: "nameVi" },
};

type TrackFormModalProps = {
  conferenceId: string;
  track?: Track;
  onClose: () => void;
};

export function TrackFormModal({ conferenceId, track, onClose }: TrackFormModalProps) {
  const { t, i18n } = useTranslation();
  const { message } = App.useApp();
  const [form] = Form.useForm<TrackRequest>();
  const addTrack = useAddTrack(conferenceId);
  const updateTrack = useUpdateTrack(conferenceId);
  const deleteTrack = useDeleteTrack(conferenceId);
  const rules = useConferenceFormRules();

  // Thêm hay sửa dùng chung form, chỉ khác mutation
  const mutation = track ? updateTrack : addTrack;
  const alertError = useFormErrors(form, mutation.error, trackErrorOptions);
  const title = track ? t("tracks.editTitle") : t("tracks.addTitle");

  // ---------- LƯU ----------

  function submit(fields: TrackRequest) {
    if (mutation.isPending) {
      return;
    }

    const request = { nameVi: fields.nameVi.trim(), nameEn: fields.nameEn.trim() };

    function finish() {
      void message.success(t("tracks.saved"));
      onClose();
    }

    if (track) {
      updateTrack.mutate({ trackId: track.id, request }, { onSuccess: finish });
    } else {
      addTrack.mutate(request, { onSuccess: finish });
    }
  }

  // ---------- XÓA ----------

  function removeTrack(trackToRemove: Track) {
    deleteTrack.mutate(trackToRemove.id, {
      onSuccess: () => {
        void message.success(t("tracks.deleted"));
        onClose();
      },
    });
  }

  return (
    <Modal
      open
      title={title}
      onCancel={onClose}
      // Bấm ra ngoài hộp không đóng, tránh mất dữ liệu đang nhập
      maskClosable={false}
      footer={
        <Flex justify="space-between" gap="small">
          {/* Xóa (chỉ khi sửa) */}
          <div>
            {track && (
              <Popconfirm
                title={t("tracks.deleteTitle", { name: getTrackName(track, i18n.language) })}
                okText={t("common.delete")}
                cancelText={t("common.cancel")}
                okButtonProps={{ danger: true }}
                onConfirm={() => removeTrack(track)}
              >
                <Button danger loading={deleteTrack.isPending}>
                  {t("tracks.delete")}
                </Button>
              </Popconfirm>
            )}
          </div>

          {/* Hủy và lưu */}
          <Space>
            <Button onClick={onClose}>{t("common.cancel")}</Button>
            <Button type="primary" loading={mutation.isPending} onClick={() => form.submit()}>
              {t("common.save")}
            </Button>
          </Space>
        </Flex>
      }
    >
      <Form
        form={form}
        aria-label={title}
        layout="vertical"
        initialValues={track ? { nameVi: track.nameVi, nameEn: track.nameEn } : {}}
        onFinish={submit}
        disabled={mutation.isPending}
      >
        {/* Lỗi lưu / xóa không gắn được vào ô nào (vd TooManyTracks, TrackInUse) */}
        {alertError && (
          <Form.Item>
            <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />
          </Form.Item>
        )}
        {deleteTrack.error && (
          <Form.Item>
            <Alert type="error" showIcon message={getErrorMessage(t, deleteTrack.error)} />
          </Form.Item>
        )}

        {/* Tên 2 thứ tiếng */}
        <Form.Item
          name="nameVi"
          label={t("conference.fields.nameVi")}
          rules={rules.requiredTextRules(100)}
        >
          <Input placeholder={t("tracks.placeholders.nameVi")} />
        </Form.Item>
        <Form.Item
          name="nameEn"
          label={t("conference.fields.nameEn")}
          rules={rules.requiredTextRules(100)}
        >
          <Input placeholder={t("tracks.placeholders.nameEn")} />
        </Form.Item>

        {/* Nút gửi ẩn: nhấn Enter trong ô là lưu (nút Lưu thật nằm ở chân hộp, ngoài form) */}
        <button type="submit" hidden />
      </Form>
    </Modal>
  );
}
