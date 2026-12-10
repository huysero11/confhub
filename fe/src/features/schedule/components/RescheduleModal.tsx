// RescheduleModal.tsx — hộp "Xếp lại" (UC19): từ bản đang xem, giữ tối đa vị trí cũ, chỉ dời phiên bắt buộc.
// Danh sách phiên đã xếp có ô Ghim, mặc định theo bản gốc (BR79); phiên ghim không bị dời, không đổi phòng.
import { useState } from "react";
import { App, Checkbox, Flex, Modal, Typography, theme } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useReschedule } from "../hooks/useScheduleMutations";
import { formatPlacement, getSessionTitle } from "../scheduleText";
import type { ScheduleItem, ScheduleVersionDetail } from "../types";

type RescheduleModalProps = {
  conferenceId: string;
  baseVersion: ScheduleVersionDetail;
  onClose: () => void;
  onStarted: (versionId: string) => void;
};

export function RescheduleModal({
  conferenceId,
  baseVersion,
  onClose,
  onStarted,
}: RescheduleModalProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const { message } = App.useApp();
  const reschedule = useReschedule(conferenceId);

  // Phiên đã xếp, theo ngày rồi giờ; ô ghim bật sẵn cho phiên đang ghim ở bản gốc.
  const placedItems: ScheduleItem[] = [];
  const initialLockedIds: string[] = [];
  for (const item of baseVersion.items) {
    if (item.placement) {
      placedItems.push(item);
      if (item.isLocked) {
        initialLockedIds.push(item.sessionId);
      }
    }
  }
  const dayOrder = new Map<string, number>();
  baseVersion.days.forEach((day, index) => dayOrder.set(day.id, index));
  placedItems.sort((first, second) => comparePlacement(first, second, dayOrder));

  const [lockedIds, setLockedIds] = useState<string[]>(initialLockedIds);

  function toggleLock(sessionId: string, isChecked: boolean) {
    if (isChecked) {
      setLockedIds([...lockedIds, sessionId]);
    } else {
      setLockedIds(lockedIds.filter((lockedId) => lockedId !== sessionId));
    }
  }

  function start() {
    reschedule.mutate(
      { versionId: baseVersion.id, lockedSessionIds: lockedIds },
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
      title={t("schedule.reschedule.title", {
        number: baseVersion.number,
        status: t(`schedule.status.${baseVersion.status}`),
      })}
      okText={t("schedule.reschedule.ok")}
      cancelText={t("common.cancel")}
      confirmLoading={reschedule.isPending}
      onOk={start}
      onCancel={onClose}
    >
      <Flex vertical gap="small">
        <Typography.Text>{t("schedule.reschedule.body")}</Typography.Text>
        <Typography.Text type="secondary">
          {t("schedule.reschedule.pinCount", {
            count: lockedIds.length,
            total: placedItems.length,
          })}
        </Typography.Text>

        {/* Danh sách phiên đã xếp + ô ghim */}
        <Flex vertical gap={4} style={{ maxHeight: 360, overflowY: "auto" }}>
          {placedItems.map((item) => (
            <Flex key={item.sessionId} justify="space-between" align="center" gap="small">
              <Checkbox
                checked={lockedIds.includes(item.sessionId)}
                onChange={(event) => toggleLock(item.sessionId, event.target.checked)}
              >
                {getSessionTitle(item, i18n.language)}
              </Checkbox>
              <Typography.Text
                type="secondary"
                style={{ fontSize: token.fontSizeSM, whiteSpace: "nowrap" }}
              >
                {item.placement &&
                  formatPlacement(
                    item.placement,
                    baseVersion.days,
                    baseVersion.rooms,
                    i18n.language,
                  )}
              </Typography.Text>
            </Flex>
          ))}
        </Flex>
      </Flex>
    </Modal>
  );
}

// Helper của RescheduleModal (cùng file): xếp theo thứ tự ngày, rồi giờ bắt đầu.
function comparePlacement(
  first: ScheduleItem,
  second: ScheduleItem,
  dayOrder: Map<string, number>,
): number {
  const firstDay = dayOrder.get(first.placement?.dayId ?? "") ?? 0;
  const secondDay = dayOrder.get(second.placement?.dayId ?? "") ?? 0;
  if (firstDay !== secondDay) {
    return firstDay - secondDay;
  }

  return (first.placement?.startTime ?? "").localeCompare(second.placement?.startTime ?? "");
}
