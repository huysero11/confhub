// BreakFormModal.tsx — hộp thêm / sửa khung nghỉ của một ngày: tên + giờ bắt đầu – kết thúc.
// Kiểm ngay trên form: nằm trong giờ ngày, không chồng khung khác (báo tên khung bị chồng).
// Có breakSlot → sửa khung đó; không có → thêm mới. Trang chỉ vẽ hộp khi đang mở.
import { Alert, App, Form, Input, Modal, TimePicker } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useFormErrors, type FormErrorOptions } from "@/features/auth/hooks/useFormErrors";
import { useAddBreak, useUpdateBreak } from "../hooks/useBreakMutations";
import { useConferenceFormRules, type DayjsRange } from "../hooks/useConferenceFormRules";
import type { BreakSlot, ConferenceDay } from "../types";
import { API_TIME_FORMAT, parseApiTime } from "../venueTime";

type BreakFields = {
  name: string;
  hours: DayjsRange;
};

// Ô "hours" gộp startTime + endTime của backend.
const breakErrorOptions: FormErrorOptions = {
  fieldNames: { startTime: "hours", endTime: "hours" },
  codeFields: {
    BreakOverlap: "hours",
    BreakOutsideDay: "hours",
    InvalidTimeRange: "hours",
  },
};

type BreakFormModalProps = {
  conferenceId: string;
  day: ConferenceDay;
  dayNumber: number;
  breakSlot?: BreakSlot;
  onClose: () => void;
};

export function BreakFormModal({
  conferenceId,
  day,
  dayNumber,
  breakSlot,
  onClose,
}: BreakFormModalProps) {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const [form] = Form.useForm<BreakFields>();
  const addBreak = useAddBreak(conferenceId);
  const updateBreak = useUpdateBreak(conferenceId);
  const rules = useConferenceFormRules();

  // Thêm hay sửa dùng chung form, chỉ khác mutation
  const mutation = breakSlot ? updateBreak : addBreak;
  const alertError = useFormErrors(form, mutation.error, breakErrorOptions);
  const title = breakSlot
    ? t("days.editBreakTitle", { number: dayNumber })
    : t("days.addBreakTitle", { number: dayNumber });

  const initialValues: Partial<BreakFields> = breakSlot
    ? {
        name: breakSlot.name,
        hours: [parseApiTime(breakSlot.startTime), parseApiTime(breakSlot.endTime)],
      }
    : {};

  function submit(fields: BreakFields) {
    if (mutation.isPending) {
      return;
    }

    const request = {
      name: fields.name.trim(),
      startTime: fields.hours[0].format(API_TIME_FORMAT),
      endTime: fields.hours[1].format(API_TIME_FORMAT),
    };

    function finish() {
      void message.success(t("days.breakSaved"));
      onClose();
    }

    if (breakSlot) {
      updateBreak.mutate({ dayId: day.id, breakId: breakSlot.id, request }, { onSuccess: finish });
    } else {
      addBreak.mutate({ dayId: day.id, request }, { onSuccess: finish });
    }
  }

  return (
    <Modal
      open
      title={title}
      okText={t("common.save")}
      cancelText={t("common.cancel")}
      confirmLoading={mutation.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      // Bấm ra ngoài hộp không đóng, tránh mất dữ liệu đang nhập
      maskClosable={false}
    >
      <Form
        form={form}
        aria-label={title}
        layout="vertical"
        initialValues={initialValues}
        onFinish={submit}
        disabled={mutation.isPending}
      >
        {/* Lỗi không gắn được vào ô nào */}
        {alertError && (
          <Form.Item>
            <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />
          </Form.Item>
        )}

        {/* Tên và giờ của khung nghỉ */}
        <Form.Item
          name="name"
          label={t("days.fields.breakName")}
          rules={rules.requiredTextRules(100)}
        >
          <Input placeholder={t("days.placeholders.breakName")} />
        </Form.Item>
        <Form.Item
          name="hours"
          label={t("days.fields.breakHours")}
          extra={t("days.dayHoursHint", { startTime: day.startTime, endTime: day.endTime })}
          rules={rules.breakHoursRules(day, breakSlot?.id)}
        >
          <TimePicker.RangePicker
            format={API_TIME_FORMAT}
            minuteStep={15}
            needConfirm={false}
            style={{ width: "100%" }}
          />
        </Form.Item>

        {/* Nút gửi ẩn: nhấn Enter trong ô là lưu (nút Lưu thật nằm ở chân hộp, ngoài form) */}
        <button type="submit" hidden />
      </Form>
    </Modal>
  );
}
