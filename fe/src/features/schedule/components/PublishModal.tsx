// PublishModal.tsx — hộp "Công bố Bản N?" (UC17): danh sách kiểm tra ✓ / ✗ theo publishCheck của bản nháp.
// Đủ điều kiện (mọi phiên đã xếp, 0 vi phạm — BR73): nêu số người sẽ nhận email (BR75) và cho công bố.
// Chưa đủ: nút Công bố tắt, nêu việc cần làm.
import type { ReactNode } from "react";
import { Alert, App, Flex, Modal, Typography, theme } from "antd";
import { CheckCircleFilled, CloseCircleFilled } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { usePublishScheduleVersion } from "../hooks/useScheduleMutations";
import { formatPercent } from "../scheduleText";
import type { ScheduleVersionDetail } from "../types";

type PublishModalProps = {
  conferenceId: string;
  version: ScheduleVersionDetail;
  onClose: () => void;
};

export function PublishModal({ conferenceId, version, onClose }: PublishModalProps) {
  const { t, i18n } = useTranslation();
  const { message } = App.useApp();
  const publish = usePublishScheduleVersion(conferenceId);
  const check = version.publishCheck;
  const metrics = version.metrics;

  if (!check || !metrics) {
    return null;
  }

  const canPublish = check.unplacedCount === 0 && check.violationCount === 0;

  function confirmPublish() {
    publish.mutate(version.id, {
      onSuccess: (result) => {
        void message.success(
          t("schedule.publish.done", { number: version.number, count: result.recipientCount }),
        );
        onClose();
      },
      onError: (failure) => void message.error(getErrorMessage(t, failure)),
    });
  }

  return (
    <Modal
      open
      title={
        canPublish
          ? t("schedule.publish.title", { number: version.number })
          : t("schedule.publish.blockedTitle", { number: version.number })
      }
      okText={t("schedule.publish.ok")}
      cancelText={t(canPublish ? "common.cancel" : "schedule.publish.close")}
      okButtonProps={{ disabled: !canPublish }}
      confirmLoading={publish.isPending}
      onOk={confirmPublish}
      onCancel={onClose}
    >
      <Flex vertical gap="small">
        {/* Danh sách kiểm tra */}
        <CheckLine isOk={check.unplacedCount === 0}>
          {check.unplacedCount === 0
            ? t("schedule.publish.allPlaced", {
                placed: metrics.placedCount,
                total: metrics.sessionCount,
              })
            : t("schedule.publish.unplaced", { count: check.unplacedCount })}
        </CheckLine>
        <CheckLine isOk={check.violationCount === 0}>
          {check.violationCount === 0
            ? t("schedule.publish.noViolation")
            : t("schedule.publish.violations", { count: check.violationCount })}
        </CheckLine>
        {canPublish && (
          <CheckLine isOk>
            {t("schedule.publish.quality", {
              conflicts: metrics.conflictCount,
              rate: formatPercent(metrics.noLossAttendeeRate, i18n.language),
            })}
          </CheckLine>
        )}

        {/* Ai nhận email (BR75) */}
        {canPublish && (
          <Alert
            type="info"
            showIcon
            style={{ marginTop: 8 }}
            message={
              check.isFirstPublish
                ? t("schedule.publish.firstMail", { count: check.recipientCount })
                : t("schedule.publish.changedMail", {
                    sessions: check.changedSessionCount,
                    count: check.recipientCount,
                  })
            }
          />
        )}
      </Flex>
    </Modal>
  );
}

// ---------- MỘT DÒNG KIỂM TRA ----------

type CheckLineProps = {
  isOk: boolean;
  children: ReactNode;
};

function CheckLine({ isOk, children }: CheckLineProps) {
  const { token } = theme.useToken();

  return (
    <Flex gap="small" align="flex-start">
      {isOk ? (
        <CheckCircleFilled style={{ color: token.colorSuccess, marginTop: 4 }} />
      ) : (
        <CloseCircleFilled style={{ color: token.colorError, marginTop: 4 }} />
      )}
      <Typography.Text>{children}</Typography.Text>
    </Flex>
  );
}
