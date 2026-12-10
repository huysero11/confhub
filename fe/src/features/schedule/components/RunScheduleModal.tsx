// RunScheduleModal.tsx — hộp "Chạy xếp lịch" (UC15): tạo Bản N từ dữ liệu hiện tại. Phần "Tùy chọn nâng cao"
// thu gọn: phương pháp (mặc định M4) và 3 trọng số, mỗi số 0–1 bước 0,05, tổng phải bằng 1 (BR64).
// Đã có bản công bố thì cảnh báo nên dùng Xếp lại (BR80).
import { useState } from "react";
import { Alert, App, Collapse, Flex, InputNumber, Modal, Segmented, Typography, theme } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useRunSchedule } from "../hooks/useScheduleMutations";
import type { RunMethod, ScheduleWeights } from "../types";

type RunScheduleModalProps = {
  conferenceId: string;
  nextNumber: number;
  hasPublishedVersion: boolean;
  onClose: () => void;
  // Trả Id bản mới để trang chuyển sang xem bản đó.
  onStarted: (versionId: string) => void;
};

const defaultWeights: ScheduleWeights = { conflict: 0.7, load: 0.2, waste: 0.1 };
const methods: RunMethod[] = ["LocalSearch", "Restart", "Annealing"];

// Cùng sai số với backend (RunScheduleCommandValidator).
const SUM_TOLERANCE = 1e-6;

export function RunScheduleModal({
  conferenceId,
  nextNumber,
  hasPublishedVersion,
  onClose,
  onStarted,
}: RunScheduleModalProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const { message } = App.useApp();
  const runSchedule = useRunSchedule(conferenceId);
  const [method, setMethod] = useState<RunMethod>("Annealing");
  const [weights, setWeights] = useState<ScheduleWeights>(defaultWeights);

  const weightSum = weights.conflict + weights.load + weights.waste;
  const isSumValid = Math.abs(weightSum - 1) <= SUM_TOLERANCE;

  function changeWeight(key: keyof ScheduleWeights, value: number | null) {
    setWeights({ ...weights, [key]: value ?? 0 });
  }

  function run() {
    runSchedule.mutate(
      { method, weights },
      {
        onSuccess: (result) => {
          onStarted(result.id);
          onClose();
        },
        onError: (failure) => void message.error(getErrorMessage(t, failure)),
      },
    );
  }

  return (
    <Modal
      open
      title={t("schedule.run.title")}
      okText={t("schedule.run.ok")}
      cancelText={t("common.cancel")}
      okButtonProps={{ disabled: !isSumValid }}
      confirmLoading={runSchedule.isPending}
      onOk={run}
      onCancel={onClose}
    >
      <Flex vertical gap="middle">
        <Typography.Text>{t("schedule.run.body", { number: nextNumber })}</Typography.Text>

        {/* Đã công bố: chạy mới có thể khác hẳn lịch đã gửi người tham dự (BR80) */}
        {hasPublishedVersion && (
          <Alert type="warning" showIcon message={t("schedule.run.publishedWarning")} />
        )}

        {/* Tùy chọn nâng cao */}
        <Collapse
          size="small"
          items={[
            {
              key: "advanced",
              label: t("schedule.run.advanced"),
              children: (
                <Flex vertical gap="middle">
                  <Flex vertical gap="small">
                    <Typography.Text>{t("schedule.run.method")}</Typography.Text>
                    <Segmented<RunMethod>
                      value={method}
                      onChange={setMethod}
                      options={methods.map((value) => ({
                        value,
                        label: t(`schedule.run.methodOptions.${value}`),
                      }))}
                    />
                  </Flex>

                  <Flex vertical gap="small">
                    <Typography.Text>{t("schedule.run.weights")}</Typography.Text>
                    <Flex gap="small" wrap>
                      {(["conflict", "load", "waste"] as const).map((key) => (
                        <Flex key={key} vertical style={{ width: 140 }}>
                          <Typography.Text type="secondary" style={{ fontSize: token.fontSizeSM }}>
                            {t(`schedule.run.weightNames.${key}`)}
                          </Typography.Text>
                          <InputNumber
                            aria-label={t(`schedule.run.weightNames.${key}`)}
                            min={0}
                            max={1}
                            step={0.05}
                            precision={2}
                            value={weights[key]}
                            onChange={(value) => changeWeight(key, value)}
                            style={{ width: "100%" }}
                          />
                        </Flex>
                      ))}
                    </Flex>
                    <Typography.Text type={isSumValid ? "success" : "danger"}>
                      {t(isSumValid ? "schedule.run.sumOk" : "schedule.run.sumInvalid", {
                        sum: weightSum.toFixed(2),
                      })}
                    </Typography.Text>
                  </Flex>

                  <Typography.Text type="secondary">{t("schedule.run.methodNote")}</Typography.Text>
                </Flex>
              ),
            },
          ]}
        />
      </Flex>
    </Modal>
  );
}
