// DayFormModal.tsx — hộp thêm / sửa một ngày tổ chức: ngày + giờ bắt đầu – kết thúc.
// Có day → sửa ngày đó; không có → thêm ngày mới (giờ mặc định 08:00 – 17:00).
// Trang chỉ vẽ hộp khi đang mở, đóng là gỡ hẳn → mỗi lần mở là form và lỗi mới.
import { Alert, App, DatePicker, Form, Modal, TimePicker } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useFormErrors, type FormErrorOptions } from "@/features/auth/hooks/useFormErrors";
import type { Dayjs } from "@/lib/dayjs";
import { useAddDay, useUpdateDay } from "../hooks/useDayMutations";
import { useConferenceFormRules, type DayjsRange } from "../hooks/useConferenceFormRules";
import type { ConferenceDay } from "../types";
import {
  API_DATE_FORMAT,
  API_TIME_FORMAT,
  DISPLAY_DATE_FORMAT,
  parseApiDate,
  parseApiTime,
  venueNow,
} from "../venueTime";

type DayFields = {
  date: Dayjs;
  hours: DayjsRange;
};

// Ô "hours" gộp startTime + endTime của backend.
const dayErrorOptions: FormErrorOptions = {
  fieldNames: { startTime: "hours", endTime: "hours" },
  codeFields: {
    DayDateTaken: "date",
    DayInPast: "date",
    InvalidTimeRange: "hours",
    BreakOutsideDay: "hours",
  },
};

type DayFormModalProps = {
  conferenceId: string;
  day?: ConferenceDay;
  dayNumber?: number;
  onClose: () => void;
};

export function DayFormModal({ conferenceId, day, dayNumber, onClose }: DayFormModalProps) {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const [form] = Form.useForm<DayFields>();
  const addDay = useAddDay(conferenceId);
  const updateDay = useUpdateDay(conferenceId);
  const rules = useConferenceFormRules();

  // Thêm hay sửa dùng chung form, chỉ khác mutation
  const mutation = day ? updateDay : addDay;
  const alertError = useFormErrors(form, mutation.error, dayErrorOptions);

  const initialValues: Partial<DayFields> = day
    ? {
        date: parseApiDate(day.date),
        hours: [parseApiTime(day.startTime), parseApiTime(day.endTime)],
      }
    : { hours: [parseApiTime("08:00"), parseApiTime("17:00")] };

  function submit(fields: DayFields) {
    if (mutation.isPending) {
      return;
    }

    const request = {
      date: fields.date.format(API_DATE_FORMAT),
      startTime: fields.hours[0].format(API_TIME_FORMAT),
      endTime: fields.hours[1].format(API_TIME_FORMAT),
    };

    function finish() {
      void message.success(t("days.saved"));
      onClose();
    }

    if (day) {
      updateDay.mutate({ dayId: day.id, request }, { onSuccess: finish });
    } else {
      addDay.mutate(request, { onSuccess: finish });
    }
  }

  return (
    <Modal
      open
      title={day ? t("days.editDayTitle", { number: dayNumber }) : t("days.addDayTitle")}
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
        aria-label={day ? t("days.editDayTitle", { number: dayNumber }) : t("days.addDayTitle")}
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

        {/* Ngày và giờ */}
        <Form.Item name="date" label={t("days.fields.date")} rules={rules.dayDateRules}>
          <DatePicker
            format={DISPLAY_DATE_FORMAT}
            disabledDate={(date) => date.isBefore(venueNow(), "day")}
            style={{ width: "100%" }}
          />
        </Form.Item>
        <Form.Item name="hours" label={t("days.fields.hours")} rules={rules.dayHoursRules}>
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
