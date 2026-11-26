// ConferenceDetailsForm.tsx — form sửa thông tin hội nghị ở màn Tổng quan (UC03 luồng con).
// Sửa được mọi trường của lúc tạo trừ ngày tổ chức (sửa ở tab Ngày). Nút Lưu chỉ bật khi đã đổi.
import { useState } from "react";
import { Alert, App, Button, Card, Flex, Form, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useFormErrors, type FormErrorOptions } from "@/features/auth/hooks/useFormErrors";
import { toDetailsFields, toDetailsRequest, type ConferenceDetailsFields } from "../formValues";
import { useUpdateConference } from "../hooks/useConferenceMutations";
import { useConferenceFormRules } from "../hooks/useConferenceFormRules";
import type { ConferenceDetail } from "../types";
import { combineDateAndTime, parseApiDate, parseApiTime } from "../venueTime";
import { ConferenceInfoFields, RegistrationFields } from "./ConferenceFormFields";

const detailsErrorOptions: FormErrorOptions = {
  codeFields: {
    RegistrationCloseInPast: "registrationCloseAt",
    RegistrationCloseAfterStart: "registrationCloseAt",
  },
};

type ConferenceDetailsFormProps = {
  conference: ConferenceDetail;
};

export function ConferenceDetailsForm({ conference }: ConferenceDetailsFormProps) {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const [form] = Form.useForm<ConferenceDetailsFields>();
  const [isChanged, setIsChanged] = useState(false);
  const updateConference = useUpdateConference(conference.id);
  const rules = useConferenceFormRules();
  const alertError = useFormErrors(form, updateConference.error, detailsErrorOptions);

  // Giờ bắt đầu ngày đầu tiên của hội nghị (backend trả các ngày đã sắp theo ngày).
  function getFirstDayStart() {
    const firstDay = conference.days[0];
    if (!firstDay) {
      return null;
    }

    return combineDateAndTime(parseApiDate(firstDay.date), parseApiTime(firstDay.startTime));
  }

  function submit(fields: ConferenceDetailsFields) {
    if (updateConference.isPending) {
      return;
    }

    updateConference.mutate(toDetailsRequest(fields), {
      onSuccess: () => {
        setIsChanged(false);
        void message.success(t("conferences.overview.saved"));
      },
    });
  }

  return (
    <Card title={t("conferences.overview.info")}>
      <Form
        form={form}
        aria-label={t("conferences.overview.info")}
        layout="vertical"
        initialValues={toDetailsFields(conference)}
        onValuesChange={() => setIsChanged(true)}
        onFinish={submit}
        disabled={updateConference.isPending}
      >
        {/* Lỗi không gắn được vào ô nào */}
        {alertError && (
          <Form.Item>
            <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />
          </Form.Item>
        )}

        {/* Các ô thông tin */}
        <ConferenceInfoFields />
        <RegistrationFields
          registrationCloseRules={rules.registrationCloseRules(getFirstDayStart)}
        />

        {/* Ghi chú và nút lưu */}
        <Flex justify="space-between" align="center" gap="middle" wrap>
          <Typography.Text type="secondary">{t("conferences.overview.daysNote")}</Typography.Text>
          <Button
            type="primary"
            htmlType="submit"
            disabled={!isChanged}
            loading={updateConference.isPending}
          >
            {t("conferences.overview.save")}
          </Button>
        </Flex>
      </Form>
    </Card>
  );
}
