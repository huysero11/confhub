// CreateAccountModal.tsx — hộp tạo tài khoản Nhân viên vận hành / Quản trị viên (BR88).
// Không có ô mật khẩu: hệ thống gửi link đặt mật khẩu tới email vừa nhập.
import { Alert, App, Form, Input, Modal, Segmented } from "antd";
import { useTranslation } from "react-i18next";
import { useAuthFormRules } from "@/features/auth/hooks/useAuthFormRules";
import { useFormErrors } from "@/features/auth/hooks/useFormErrors";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useCreateAccount } from "../hooks/useAccountMutations";
import type { CreateAccountRequest } from "../types";

type CreateAccountModalProps = {
  onClose: () => void;
};

export function CreateAccountModal({ onClose }: CreateAccountModalProps) {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const [form] = Form.useForm<CreateAccountRequest>();
  const { fullNameRules, emailRules } = useAuthFormRules(form);
  const createAccount = useCreateAccount();
  const alertError = useFormErrors(form, createAccount.error);

  function submit(fields: CreateAccountRequest) {
    if (createAccount.isPending) {
      return;
    }

    const request = {
      role: fields.role,
      fullName: fields.fullName.trim(),
      email: fields.email.trim(),
    };

    createAccount.mutate(request, {
      onSuccess: () => {
        void message.success(t("accounts.created", { email: request.email }));
        onClose();
      },
    });
  }

  return (
    <Modal
      open
      title={t("accounts.create")}
      okText={t("accounts.createSubmit")}
      cancelText={t("common.cancel")}
      confirmLoading={createAccount.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      // Bấm ra ngoài hộp không đóng, tránh mất dữ liệu đang nhập
      maskClosable={false}
    >
      <Form
        form={form}
        aria-label={t("accounts.create")}
        layout="vertical"
        initialValues={{ role: "Staff" }}
        onFinish={submit}
        disabled={createAccount.isPending}
      >
        {/* Lỗi không gắn được vào ô nào */}
        {alertError && (
          <Form.Item>
            <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />
          </Form.Item>
        )}

        {/* Vai trò */}
        <Form.Item name="role" label={t("accounts.columns.role")} extra={t("accounts.roleHint")}>
          <Segmented
            options={[
              { value: "Staff", label: t("role.Staff.name") },
              { value: "Admin", label: t("role.Admin.name") },
            ]}
          />
        </Form.Item>

        {/* Họ tên, email */}
        <Form.Item name="fullName" label={t("auth.fields.fullName")} rules={fullNameRules}>
          <Input autoComplete="off" />
        </Form.Item>
        <Form.Item name="email" label={t("auth.fields.email")} rules={emailRules}>
          <Input inputMode="email" autoComplete="off" />
        </Form.Item>

        <Alert type="info" showIcon message={t("accounts.passwordHint")} />

        {/* Nút gửi ẩn: nhấn Enter trong ô là tạo (nút Tạo thật nằm ở chân hộp, ngoài form) */}
        <button type="submit" hidden />
      </Form>
    </Modal>
  );
}
