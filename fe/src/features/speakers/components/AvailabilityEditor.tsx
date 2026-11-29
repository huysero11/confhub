// AvailabilityEditor.tsx — khung khai giờ rảnh theo từng ngày (UC07; BTC sửa thay — UC05).
// Mỗi ngày chọn Cả ngày / Không tham gia / Một số khung giờ (BR37); kiểm BR38 ngay trên form rồi
// gọi onSave với đủ mọi ngày. Không tự gọi API: BTC (T3.6) và diễn giả (T3.4) khác endpoint.
import { useState } from "react";
import {
  Alert,
  Button,
  Card,
  Flex,
  Form,
  Grid,
  Segmented,
  Space,
  TimePicker,
  Typography,
  type FormInstance,
} from "antd";
import { CloseOutlined, PlusOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { formatDate, formatWeekday } from "@/features/conferences/dateText";
import type { DayjsRange } from "@/features/conferences/hooks/useConferenceFormRules";
import { API_TIME_FORMAT, parseApiTime } from "@/features/conferences/venueTime";
import { useAvailabilityRules } from "../hooks/useAvailabilityRules";
import type {
  Availability,
  AvailabilityDay,
  AvailabilityMode,
  AvailabilityRequest,
} from "../types";

type DayFields = {
  mode: AvailabilityMode;
  ranges?: DayjsRange[];
};

type AvailabilityFields = {
  days: DayFields[];
};

const modes: AvailabilityMode[] = ["AllDay", "Unavailable", "Ranges"];

type AvailabilityEditorProps = {
  availability: Availability;
  isSaving: boolean;
  saveError: unknown;
  onSave: (request: AvailabilityRequest) => void;
  onCancel: () => void;
};

export function AvailabilityEditor({
  availability,
  isSaving,
  saveError,
  onSave,
  onCancel,
}: AvailabilityEditorProps) {
  const { t } = useTranslation();
  const [form] = Form.useForm<AvailabilityFields>();
  const [isNothingAvailable, setIsNothingAvailable] = useState(false);

  // ---------- LƯU ----------

  // Gửi đủ mọi ngày (backend kiểm DaysMismatch); ngày không phải "Một số khung giờ" gửi ranges rỗng.
  function submit(fields: AvailabilityFields) {
    const days = [];
    let isAnyDayAvailable = false;

    for (let index = 0; index < availability.days.length; index++) {
      const dayFields = fields.days[index];
      const ranges = [];

      if (dayFields.mode === "Ranges") {
        for (const range of dayFields.ranges ?? []) {
          ranges.push({
            startTime: range[0].format(API_TIME_FORMAT),
            endTime: range[1].format(API_TIME_FORMAT),
          });
        }
      }

      if (dayFields.mode !== "Unavailable") {
        isAnyDayAvailable = true;
      }

      days.push({ dayId: availability.days[index].dayId, mode: dayFields.mode, ranges });
    }

    // Mọi ngày "Không tham gia" sẽ thành "chưa khai = rảnh mọi lúc" → chặn (BR38, NoAvailability)
    setIsNothingAvailable(!isAnyDayAvailable);
    if (!isAnyDayAvailable) {
      return;
    }

    onSave({ days });
  }

  return (
    <Form
      form={form}
      aria-label={t("availability.title")}
      layout="vertical"
      initialValues={toAvailabilityFields(availability)}
      onFinish={submit}
      disabled={isSaving}
    >
      <Flex vertical gap="middle">
        {/* Thông báo: chưa khai, cảnh báo sau khi lưu, lỗi */}
        {!availability.declared && (
          <Alert type="info" showIcon message={t("availability.notDeclaredHint")} />
        )}
        {availability.warnings.map((code) => (
          <Alert
            key={code}
            type="warning"
            showIcon
            message={t(`availability.warnings.${code}`, {
              defaultValue: t("availability.warnings.unknown"),
            })}
          />
        ))}
        {isNothingAvailable && <Alert type="error" showIcon message={t("errors.NoAvailability")} />}
        {saveError ? <Alert type="error" showIcon message={getErrorMessage(t, saveError)} /> : null}

        {/* Mỗi ngày một thẻ */}
        {availability.days.map((day, index) => (
          <AvailabilityDayCard key={day.dayId} form={form} day={day} dayIndex={index} />
        ))}

        {/* Hủy và lưu */}
        <Flex justify="flex-end" gap="small">
          <Button onClick={onCancel}>{t("common.cancel")}</Button>
          {/* Không dùng nút submit: Enter trong ô chọn giờ sẽ gửi cả form khi chưa khai xong */}
          <Button type="primary" loading={isSaving} onClick={() => form.submit()}>
            {t("common.save")}
          </Button>
        </Flex>
      </Flex>
    </Form>
  );
}

// ---------- MỘT NGÀY ----------

type AvailabilityDayCardProps = {
  form: FormInstance<AvailabilityFields>;
  day: AvailabilityDay;
  dayIndex: number;
};

// Helper của AvailabilityEditor (cùng file): thẻ một ngày — lựa chọn + danh sách khoảng giờ.
function AvailabilityDayCard({ form, day, dayIndex }: AvailabilityDayCardProps) {
  const { t, i18n } = useTranslation();
  const rules = useAvailabilityRules();
  const screens = Grid.useBreakpoint();
  const mode = Form.useWatch(["days", dayIndex, "mode"], form) as AvailabilityMode | undefined;

  // Vừa chọn "Một số khung giờ" mà chưa có khoảng nào → thêm sẵn 1 khoảng = giờ của ngày
  function handleModeChange(nextMode: AvailabilityMode) {
    const ranges = form.getFieldValue(["days", dayIndex, "ranges"]) as DayjsRange[] | undefined;

    if (nextMode === "Ranges" && (!ranges || ranges.length === 0)) {
      form.setFieldValue(["days", dayIndex, "ranges"], [toDayRange(day)]);
    }
  }

  // Khung nghỉ để tham khảo: "11:30–13:00 Nghỉ trưa · 15:00–15:15 Tea break"
  const breakTexts = [];
  for (const breakSlot of day.breaks) {
    breakTexts.push(`${breakSlot.startTime}–${breakSlot.endTime} ${breakSlot.name}`);
  }

  return (
    <Card size="small">
      <Flex vertical gap="small">
        {/* Ngày, giờ của ngày, lựa chọn */}
        <Flex justify="space-between" align="center" gap="small" wrap>
          <Typography.Text strong>
            {t("days.dayTitle", {
              number: dayIndex + 1,
              weekday: formatWeekday(day.date, i18n.language),
              date: formatDate(day.date, i18n.language),
            })}
          </Typography.Text>
          <Typography.Text type="secondary">
            {day.dayStartTime} – {day.dayEndTime}
          </Typography.Text>
        </Flex>
        <Form.Item name={["days", dayIndex, "mode"]} noStyle>
          <Segmented
            // Màn hẹp (< sm): 3 lựa chọn xếp dọc, xếp ngang sẽ tràn khỏi thẻ
            vertical={screens.sm === false}
            options={modes.map((value) => ({ value, label: t(`availability.modes.${value}`) }))}
            onChange={(value) => handleModeChange(value as AvailabilityMode)}
          />
        </Form.Item>

        {/* Các khoảng giờ (chỉ khi "Một số khung giờ") */}
        {mode === "Ranges" && (
          <Form.List name={["days", dayIndex, "ranges"]} rules={rules.rangesListRules}>
            {(fields, { add, remove }, { errors }) => (
              <Flex vertical gap="small">
                {fields.map((field) => (
                  <Space key={field.key} align="start">
                    <Form.Item
                      name={field.name}
                      // Khoảng khác cùng ngày đổi → kiểm lại khoảng này (lỗi chồng có thể đã hết)
                      dependencies={getSiblingRangeNames(fields, field.name, dayIndex)}
                      rules={rules.rangeRules(day, dayIndex, field.name)}
                      style={{ marginBottom: 0 }}
                    >
                      <TimePicker.RangePicker
                        format={API_TIME_FORMAT}
                        minuteStep={15}
                        needConfirm={false}
                        aria-label={t("availability.rangeLabel", { number: field.name + 1 })}
                      />
                    </Form.Item>
                    <Button
                      type="text"
                      icon={<CloseOutlined />}
                      aria-label={t("availability.removeRange")}
                      onClick={() => remove(field.name)}
                    />
                  </Space>
                ))}
                <Form.ErrorList errors={errors} />
                <div>
                  <Button
                    type="dashed"
                    size="small"
                    icon={<PlusOutlined />}
                    onClick={() => add(toDayRange(day))}
                  >
                    {t("availability.addRange")}
                  </Button>
                </div>
              </Flex>
            )}
          </Form.List>
        )}

        {/* Khung nghỉ để tham khảo */}
        {breakTexts.length > 0 && (
          <Typography.Text type="secondary">
            {t("availability.breaksReference", { breaks: breakTexts.join(" · ") })}
          </Typography.Text>
        )}
      </Flex>
    </Card>
  );
}

// ---------- ĐỔI DỮ LIỆU ----------

// Helper của AvailabilityEditor (cùng file): dữ liệu API → giá trị ban đầu của form.
function toAvailabilityFields(availability: Availability): AvailabilityFields {
  const days = [];
  for (const day of availability.days) {
    const ranges: DayjsRange[] = [];
    for (const range of day.ranges) {
      ranges.push([parseApiTime(range.startTime), parseApiTime(range.endTime)]);
    }

    days.push({ mode: day.mode, ranges });
  }

  return { days };
}

// Helper của AvailabilityDayCard (cùng file): tên đầy đủ của các khoảng khác cùng ngày.
function getSiblingRangeNames(fields: { name: number }[], rangeName: number, dayIndex: number) {
  const names = [];
  for (const field of fields) {
    if (field.name !== rangeName) {
      names.push(["days", dayIndex, "ranges", field.name]);
    }
  }

  return names;
}

// Helper của AvailabilityDayCard (cùng file): khoảng mặc định = cả giờ của ngày.
function toDayRange(day: AvailabilityDay): DayjsRange {
  return [parseApiTime(day.dayStartTime), parseApiTime(day.dayEndTime)];
}
