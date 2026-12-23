// RejectAccountModal.tsx — hộp từ chối tài khoản chờ duyệt: bắt buộc lý do ≤ 500 ký tự (BR86).
// Trang chỉ vẽ hộp khi đang mở, đóng là gỡ hẳn → mỗi lần mở là form và lỗi mới.
import { Alert, App, Form, Input, Modal, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { useFormErrors } from "@/features/auth/hooks/useFormErrors";
import { getErrorMessage } from "@/i18n/errorMessage";
import { MAX_REJECT_REASON_LENGTH } from "../accountOptions";
import { useRejectAccount } from "../hooks/useAccountMutations";
import type { AccountListItem } from "../types";

type RejectAccountModalProps = {
  account: AccountListItem;
  onClose: () => void;
  onRejected: () => void;
};

export function RejectAccountModal({ account, onClose, onRejected }: RejectAccountModalProps) {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const [form] = Form.useForm<{ reason: string }>();
  const rejectAccount = useRejectAccount();
  const alertError = useFormErrors(form, rejectAccount.error);
  const title = t("accounts.rejectTitle", { name: account.fullName });

  function submit(fields: { reason: string }) {
    if (rejectAccount.isPending) {
      return;
    }

    rejectAccount.mutate(
      { userId: account.id, reason: fields.reason.trim() },
      {
        onSuccess: () => {
          void message.success(t("accounts.rejected", { name: account.fullName }));
          onRejected();
        },
      },
    );
  }

  return (
    <Modal
      open
      title={title}
      okText={t("accounts.reject")}
      okButtonProps={{ danger: true }}
      cancelText={t("common.cancel")}
      confirmLoading={rejectAccount.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      // Bấm ra ngoài hộp không đóng, tránh mất dữ liệu đang nhập
      maskClosable={false}
    >
      <Typography.Paragraph>{t("accounts.rejectBody")}</Typography.Paragraph>

      <Form
        form={form}
        aria-label={title}
        layout="vertical"
        onFinish={submit}
        disabled={rejectAccount.isPending}
      >
        {/* Lỗi không gắn được vào ô nào (vd quản trị viên khác vừa duyệt) */}
        {alertError && (
          <Form.Item>
            <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />
          </Form.Item>
        )}

        <Form.Item
          name="reason"
          label={t("accounts.fields.reason")}
          rules={[
            { required: true, whitespace: true, message: t("validation.NotEmptyValidator") },
            {
              max: MAX_REJECT_REASON_LENGTH,
              transform: (reason: string | undefined) => reason?.trim(),
              message: t("validation.maxLength", { max: MAX_REJECT_REASON_LENGTH }),
            },
          ]}
        >
          <Input.TextArea rows={4} count={{ show: true, max: MAX_REJECT_REASON_LENGTH }} />
        </Form.Item>
      </Form>
    </Modal>
  );
}
