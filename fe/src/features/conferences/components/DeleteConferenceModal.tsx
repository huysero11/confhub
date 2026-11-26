// DeleteConferenceModal.tsx — hộp xác nhận xóa hội nghị (chỉ hội nghị Nháp — BR24).
// Liệt kê những gì sẽ mất, bắt gõ lại tên hội nghị; xóa xong về danh sách.
import { useState } from "react";
import { Alert, App, Flex, Input, Modal, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";
import { getErrorMessage } from "@/i18n/errorMessage";
import { getConferenceName } from "../conferenceName";
import { useDeleteConference } from "../hooks/useConferenceMutations";
import { useTrackCount, type ConferenceStats } from "../hooks/useConferenceStats";
import type { ConferenceDetail } from "../types";

type DeleteConferenceModalProps = {
  conference: ConferenceDetail;
  stats: ConferenceStats | null;
  onClose: () => void;
};

export function DeleteConferenceModal({ conference, stats, onClose }: DeleteConferenceModalProps) {
  const { t, i18n } = useTranslation();
  const { message } = App.useApp();
  const navigate = useNavigate();
  const [typedName, setTypedName] = useState("");
  const deleteConference = useDeleteConference(conference.id);
  const trackCount = useTrackCount(conference.id);

  // Gõ đúng tên đang hiện (theo ngôn ngữ đang chọn) mới bật nút Xóa.
  const name = getConferenceName(conference, i18n.language);
  const isNameMatched = typedName.trim() === name;

  function confirmDelete() {
    if (!isNameMatched || deleteConference.isPending) {
      return;
    }

    deleteConference.mutate(undefined, {
      onSuccess: () => {
        void message.success(t("conferences.delete.success"));
        void navigate("/manage/conferences", { replace: true });
      },
    });
  }

  return (
    <Modal
      open
      title={t("conferences.delete.title", { name })}
      okText={t("common.delete")}
      cancelText={t("common.cancel")}
      okButtonProps={{ danger: true, disabled: !isNameMatched }}
      confirmLoading={deleteConference.isPending}
      onOk={confirmDelete}
      onCancel={onClose}
    >
      <Flex vertical gap="middle">
        {/* Những gì sẽ bị xóa theo */}
        <Alert
          type="warning"
          showIcon
          message={t("conferences.delete.description", {
            days: stats?.dayCount ?? "…",
            breaks: stats?.breakCount ?? "…",
            rooms: stats?.roomCount ?? "…",
            tracks: trackCount ?? "…",
            sessions: stats?.sessionCount ?? "…",
            invitations: stats?.invitationCount ?? "…",
          })}
        />

        {/* Lỗi khi xóa */}
        {deleteConference.error && (
          <Alert type="error" showIcon message={getErrorMessage(t, deleteConference.error)} />
        )}

        {/* Gõ lại tên để xác nhận */}
        <Flex vertical gap="small">
          <Typography.Text>{t("conferences.delete.confirmLabel")}</Typography.Text>
          <Input
            aria-label={t("conferences.delete.confirmLabel")}
            placeholder={name}
            value={typedName}
            onChange={(event) => setTypedName(event.target.value)}
            onPressEnter={confirmDelete}
          />
        </Flex>
      </Flex>
    </Modal>
  );
}
