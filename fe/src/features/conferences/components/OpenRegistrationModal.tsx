// OpenRegistrationModal.tsx — hộp chọn hạn đăng ký, dùng cho Mở đăng ký, Gia hạn và Mở lại (cùng một API).
// Điền sẵn hạn hiện tại nếu còn ở tương lai; kiểm ngay: ở tương lai, không sau giờ bắt đầu ngày đầu (BR45).
// Không có nút gửi ẩn: Enter trong ô chọn giờ khi giờ chưa nhận sẽ gửi nhầm (bài học T3.6).
import { Alert, App, DatePicker, Form, Modal } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import type { Dayjs } from "@/lib/dayjs";
import { useFormErrors, type FormErrorOptions } from "@/features/auth/hooks/useFormErrors";
import { getFirstDayStart } from "../firstDayStart";
import { useConferenceFormRules } from "../hooks/useConferenceFormRules";
import { useOpenRegistration } from "../hooks/useRegistrationOpening";
import type { ConferenceDetail } from "../types";
import { DISPLAY_DATE_TIME_FORMAT, fromVenueIso, toVenueIso, venueNow } from "../venueTime";

const openErrorOptions: FormErrorOptions = {
  codeFields: {
    RegistrationCloseInPast: "registrationCloseAt",
    RegistrationCloseAfterStart: "registrationCloseAt",
  },
};

// open: hội nghị Nháp · extend: đang nhận đăng ký · reopen: đã đóng.
export type OpenRegistrationMode = "open" | "extend" | "reopen";

type OpenRegistrationFields = {
  registrationCloseAt: Dayjs;
};

type OpenRegistrationModalProps = {
  conference: ConferenceDetail;
  mode: OpenRegistrationMode;
  onClose: () => void;
};

export function OpenRegistrationModal({ conference, mode, onClose }: OpenRegistrationModalProps) {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const [form] = Form.useForm<OpenRegistrationFields>();
  const openRegistration = useOpenRegistration(conference.id);
  const rules = useConferenceFormRules();
  const alertError = useFormErrors(form, openRegistration.error, openErrorOptions);
  const title = t(`registrationCard.${mode}Title`);
  const firstDayStart = getFirstDayStart(conference);

  // Hạn cũ đã qua (vd mở lại sau khi tự đóng) thì để trống, buộc chọn hạn mới.
  const currentCloseAt = fromVenueIso(conference.registrationCloseAt);
  const initialCloseAt = currentCloseAt.isAfter(venueNow()) ? currentCloseAt : undefined;

  function submit(fields: OpenRegistrationFields) {
    if (openRegistration.isPending) {
      return;
    }

    openRegistration.mutate(
      { registrationCloseAt: toVenueIso(fields.registrationCloseAt) },
      {
        onSuccess: () => {
          void message.success(t(`registrationCard.${mode}Done`));
          onClose();
        },
      },
    );
  }

  return (
    <Modal
      open
      title={title}
      okText={t(`registrationCard.${mode}`)}
      cancelText={t("common.cancel")}
      confirmLoading={openRegistration.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      maskClosable={false}
    >
      <Form
        form={form}
        // Tên form làm tiền tố id ô ("openRegistration_registrationCloseAt"), tránh trùng id với ô hạn
        // của form thông tin hội nghị cùng trang.
        name="openRegistration"
        aria-label={title}
        layout="vertical"
        initialValues={{ registrationCloseAt: initialCloseAt }}
        onFinish={submit}
        disabled={openRegistration.isPending}
      >
        {/* Lỗi không gắn được vào ô nào (thiếu vé / phiên, trạng thái không cho mở) */}
        {alertError && (
          <Form.Item>
            <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />
          </Form.Item>
        )}

        {/* Hạn đăng ký (giờ nơi tổ chức) */}
        <Form.Item
          name="registrationCloseAt"
          label={t("conference.fields.registrationCloseAt")}
          extra={
            firstDayStart
              ? t("registrationCard.deadlineHint", {
                  start: firstDayStart.format("HH:mm DD/MM/YYYY"),
                })
              : undefined
          }
          rules={rules.registrationCloseRules(() => firstDayStart)}
        >
          <DatePicker
            showTime={{ format: "HH:mm" }}
            needConfirm={false}
            format={DISPLAY_DATE_TIME_FORMAT}
            disabledDate={(date) => date.isBefore(venueNow(), "day")}
            style={{ width: "100%" }}
          />
        </Form.Item>

        {/* Chế độ duyệt hiện tại (đổi ở form thông tin hội nghị) */}
        <Alert
          type="info"
          showIcon
          message={
            conference.requireApproval
              ? t("registrationCard.approvalManual")
              : t("registrationCard.approvalAuto")
          }
        />
      </Form>
    </Modal>
  );
}
