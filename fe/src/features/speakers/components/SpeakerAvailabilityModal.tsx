// SpeakerAvailabilityModal.tsx — hộp BTC sửa thay giờ rảnh của một diễn giả (UC05) — dùng khi diễn
// giả báo qua điện thoại / email. Bên trong là AvailabilityEditor dùng chung với màn của diễn giả.
// Lưu xong không có cảnh báo → đóng; có cảnh báo BR40 → giữ hộp để BTC đọc.
import { Alert, App, Flex, Modal, Skeleton, theme } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import {
  useSpeakerAvailability,
  useUpdateSpeakerAvailability,
} from "../hooks/useSpeakerAvailability";
import type { AvailabilityRequest, ConferenceSpeaker } from "../types";
import { AvailabilityEditor } from "./AvailabilityEditor";

type SpeakerAvailabilityModalProps = {
  conferenceId: string;
  conferenceName: string;
  speaker: ConferenceSpeaker;
  onClose: () => void;
};

export function SpeakerAvailabilityModal({
  conferenceId,
  conferenceName,
  speaker,
  onClose,
}: SpeakerAvailabilityModalProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const { message } = App.useApp();
  const availabilityQuery = useSpeakerAvailability(conferenceId, speaker.speakerId);
  const updateAvailability = useUpdateSpeakerAvailability(conferenceId, speaker.speakerId);
  const availability = availabilityQuery.data;

  function save(request: AvailabilityRequest) {
    updateAvailability.mutate(request, {
      onSuccess: (saved) => {
        void message.success(t("availability.saved"));
        if (saved.warnings.length === 0) {
          onClose();
        }
      },
    });
  }

  return (
    <Modal
      open
      width={token.screenMD}
      title={t("speakers.availabilityTitle", {
        name: speaker.fullName,
        conference: conferenceName,
      })}
      footer={null}
      onCancel={onClose}
      // Bấm ra ngoài hộp không đóng, tránh mất dữ liệu đang nhập
      maskClosable={false}
    >
      <Flex vertical gap="middle">
        <Alert type="warning" showIcon message={t("speakers.editOnBehalf")} />

        {/* Đang tải / lỗi / khung khai */}
        {!availability && availabilityQuery.error ? (
          <Alert type="error" showIcon message={getErrorMessage(t, availabilityQuery.error)} />
        ) : null}
        {!availability && !availabilityQuery.error && <Skeleton active />}
        {availability && (
          <AvailabilityEditor
            availability={availability}
            isSaving={updateAvailability.isPending}
            saveError={updateAvailability.error}
            onSave={save}
            onCancel={onClose}
          />
        )}
      </Flex>
    </Modal>
  );
}
