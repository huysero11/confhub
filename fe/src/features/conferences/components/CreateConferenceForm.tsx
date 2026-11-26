// CreateConferenceForm.tsx — form tạo hội nghị (UC03 luồng chính).
// 2 thẻ: Thông tin chung · Thời gian (khoảng ngày, giờ mặc định, hạn đăng ký, cần duyệt).
// Tạo xong chuyển sang tab "Ngày và khung nghỉ" để BTC chỉnh giờ từng ngày (UC03 bước 5).
import { Alert, App, Button, Card, DatePicker, Flex, Form, TimePicker } from "antd";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useFormErrors, type FormErrorOptions } from "@/features/auth/hooks/useFormErrors";
import { toDetailsRequest, type ConferenceDetailsFields } from "../formValues";
import { useCreateConference } from "../hooks/useConferenceMutations";
import { useConferenceFormRules, type DayjsRange } from "../hooks/useConferenceFormRules";
import {
  API_DATE_FORMAT,
  API_TIME_FORMAT,
  DISPLAY_DATE_FORMAT,
  combineDateAndTime,
  parseApiTime,
  venueNow,
} from "../venueTime";
import { ConferenceInfoFields, RegistrationFields } from "./ConferenceFormFields";

type CreateConferenceFields = ConferenceDetailsFields & {
  dates: DayjsRange;
  dayHours: DayjsRange;
};

// Ô "dates" gộp startDate + endDate, ô "dayHours" gộp dayStartTime + dayEndTime của backend.
const createErrorOptions: FormErrorOptions = {
  fieldNames: {
    startDate: "dates",
    endDate: "dates",
    dayStartTime: "dayHours",
    dayEndTime: "dayHours",
  },
  codeFields: {
    DayInPast: "dates",
    TooManyDays: "dates",
    InvalidTimeRange: "dayHours",
    RegistrationCloseInPast: "registrationCloseAt",
    RegistrationCloseAfterStart: "registrationCloseAt",
  },
};

export function CreateConferenceForm() {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const navigate = useNavigate();
  const [form] = Form.useForm<CreateConferenceFields>();
  const createConference = useCreateConference();
  const rules = useConferenceFormRules();
  const alertError = useFormErrors(form, createConference.error, createErrorOptions);

  // Giờ bắt đầu ngày đầu tiên = ngày "từ" + giờ bắt đầu mặc định (để kiểm hạn đăng ký — BR22).
  function getFirstDayStart() {
    const dates = form.getFieldValue("dates") as DayjsRange | undefined;
    const dayHours = form.getFieldValue("dayHours") as DayjsRange | undefined;

    if (!dates || !dayHours) {
      return null;
    }

    return combineDateAndTime(dates[0], dayHours[0]);
  }

  function submit(fields: CreateConferenceFields) {
    if (createConference.isPending) {
      return;
    }

    const request = {
      ...toDetailsRequest(fields),
      startDate: fields.dates[0].format(API_DATE_FORMAT),
      endDate: fields.dates[1].format(API_DATE_FORMAT),
      dayStartTime: fields.dayHours[0].format(API_TIME_FORMAT),
      dayEndTime: fields.dayHours[1].format(API_TIME_FORMAT),
    };

    createConference.mutate(request, {
      onSuccess: (created) => {
        void message.success(t("conferences.create.success"));
        void navigate(`/manage/conferences/${created.id}/days`);
      },
    });
  }

  return (
    <Form
      form={form}
      aria-label={t("conferences.create.title")}
      layout="vertical"
      initialValues={{
        dayHours: [parseApiTime("08:00"), parseApiTime("17:00")],
        requireApproval: true,
      }}
      onFinish={submit}
      disabled={createConference.isPending}
    >
      <Flex vertical gap="middle">
        {/* Lỗi không gắn được vào ô nào */}
        {alertError && <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />}

        {/* Thông tin chung */}
        <Card title={t("conferences.create.general")}>
          <ConferenceInfoFields />
        </Card>

        {/* Thời gian */}
        <Card title={t("conferences.create.time")}>
          <Form.Item
            name="dates"
            label={t("conference.fields.dates")}
            extra={t("conference.fields.datesHint")}
            rules={rules.dateRangeRules}
          >
            <DatePicker.RangePicker
              format={DISPLAY_DATE_FORMAT}
              disabledDate={(date) => date.isBefore(venueNow(), "day")}
              style={{ width: "100%" }}
            />
          </Form.Item>
          <Form.Item
            name="dayHours"
            label={t("conference.fields.dayHours")}
            rules={rules.dayHoursRules}
          >
            <TimePicker.RangePicker
              format={API_TIME_FORMAT}
              minuteStep={15}
              needConfirm={false}
              style={{ width: "100%" }}
            />
          </Form.Item>
          <RegistrationFields
            registrationCloseRules={rules.registrationCloseRules(getFirstDayStart)}
          />
        </Card>

        {/* Nút hủy và tạo */}
        <Flex justify="flex-end" gap="small">
          <Button onClick={() => void navigate("/manage/conferences")}>{t("common.cancel")}</Button>
          <Button type="primary" htmlType="submit" loading={createConference.isPending}>
            {t("conferences.create.submit")}
          </Button>
        </Flex>
      </Flex>
    </Form>
  );
}
