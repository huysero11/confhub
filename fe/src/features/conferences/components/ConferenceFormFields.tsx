// ConferenceFormFields.tsx — các ô thông tin hội nghị dùng chung cho form Tạo và form Tổng quan.
// ConferenceInfoFields: tên, mô tả (vi + en), địa điểm. RegistrationFields: hạn đăng ký, cần duyệt.
// Phải đặt bên trong <Form>; tên ô khớp ConferenceDetailsFields (formValues.ts).
import { Col, DatePicker, Form, Input, Row, Switch, theme } from "antd";
import type { Rule } from "antd/es/form";
import { useTranslation } from "react-i18next";
import { useConferenceFormRules } from "../hooks/useConferenceFormRules";
import { DISPLAY_DATE_TIME_FORMAT, venueNow } from "../venueTime";

// ---------- TÊN, MÔ TẢ, ĐỊA ĐIỂM ----------

export function ConferenceInfoFields() {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const rules = useConferenceFormRules();

  return (
    <>
      {/* Tên 2 thứ tiếng (bắt buộc cả 2 — BR17) */}
      <Row gutter={token.marginMD}>
        <Col xs={24} md={12}>
          <Form.Item
            name="nameVi"
            label={t("conference.fields.nameVi")}
            rules={rules.requiredTextRules(200)}
          >
            <Input placeholder={t("conference.placeholders.nameVi")} />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item
            name="nameEn"
            label={t("conference.fields.nameEn")}
            rules={rules.requiredTextRules(200)}
          >
            <Input placeholder={t("conference.placeholders.nameEn")} />
          </Form.Item>
        </Col>
      </Row>

      {/* Mô tả 2 thứ tiếng (tùy chọn, nhập bản này thì phải nhập bản kia) */}
      <Row gutter={token.marginMD}>
        <Col xs={24} md={12}>
          <Form.Item
            name="descriptionVi"
            label={t("conference.fields.descriptionVi")}
            dependencies={["descriptionEn"]}
            rules={rules.descriptionRules("descriptionEn")}
          >
            <Input.TextArea
              autoSize={{ minRows: 2, maxRows: 6 }}
              placeholder={t("conference.placeholders.descriptionVi")}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item
            name="descriptionEn"
            label={t("conference.fields.descriptionEn")}
            dependencies={["descriptionVi"]}
            rules={rules.descriptionRules("descriptionVi")}
          >
            <Input.TextArea
              autoSize={{ minRows: 2, maxRows: 6 }}
              placeholder={t("conference.placeholders.descriptionEn")}
            />
          </Form.Item>
        </Col>
      </Row>

      {/* Địa điểm */}
      <Form.Item
        name="venue"
        label={t("conference.fields.venue")}
        rules={rules.requiredTextRules(300)}
      >
        <Input placeholder={t("conference.placeholders.venue")} />
      </Form.Item>
    </>
  );
}

// ---------- HẠN ĐĂNG KÝ, CẦN DUYỆT ----------

type RegistrationFieldsProps = {
  // Quy tắc hạn đăng ký (cần biết giờ bắt đầu ngày đầu tiên — khác nhau giữa Tạo và Tổng quan).
  registrationCloseRules: Rule[];
  // Đã mở đăng ký: hạn chỉ đổi qua nút Gia hạn / Mở lại ở thẻ Đăng ký tham dự (BR46).
  isCloseAtLocked?: boolean;
};

export function RegistrationFields({
  registrationCloseRules,
  isCloseAtLocked = false,
}: RegistrationFieldsProps) {
  const { t } = useTranslation();

  return (
    <>
      {/* Hạn đăng ký (giờ nơi tổ chức) */}
      <Form.Item
        name="registrationCloseAt"
        label={t("conference.fields.registrationCloseAt")}
        extra={isCloseAtLocked ? t("conference.fields.registrationCloseAtLocked") : undefined}
        rules={isCloseAtLocked ? [] : registrationCloseRules}
      >
        <DatePicker
          disabled={isCloseAtLocked}
          showTime={{ format: "HH:mm" }}
          // Gõ / chọn xong là nhận luôn, không phải bấm thêm nút OK.
          needConfirm={false}
          format={DISPLAY_DATE_TIME_FORMAT}
          disabledDate={(date) => date.isBefore(venueNow(), "day")}
          style={{ width: "100%" }}
        />
      </Form.Item>

      {/* Cần ban tổ chức duyệt đăng ký */}
      <Form.Item
        name="requireApproval"
        label={t("conference.fields.requireApproval")}
        extra={t("conference.fields.requireApprovalHint")}
        valuePropName="checked"
      >
        <Switch />
      </Form.Item>
    </>
  );
}
