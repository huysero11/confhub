// ConferenceDaysPage.tsx — trang Ngày và khung nghỉ (/manage/conferences/:conferenceId/days).
// Mỗi ngày một thẻ (DayCard); trang giữ trạng thái hộp thêm / sửa ngày, khung nghỉ và gọi xóa.
import { useState } from "react";
import { Alert, App, Button, Flex } from "antd";
import { PlusOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { PageHeader } from "@/components/PageHeader";
import { getErrorMessage } from "@/i18n/errorMessage";
import { BreakFormModal } from "../components/BreakFormModal";
import { ConferenceQueryFallback } from "../components/ConferenceQueryFallback";
import { DayCard } from "../components/DayCard";
import { DayFormModal } from "../components/DayFormModal";
import { formatDate } from "../dateText";
import { useDeleteBreak } from "../hooks/useBreakMutations";
import { useConference } from "../hooks/useConference";
import { useConferenceIdParam } from "../hooks/useConferenceIdParam";
import { useDeleteDay } from "../hooks/useDayMutations";
import type { BreakSlot, ConferenceDay } from "../types";

// Hộp đang mở: thêm ngày (day rỗng) hoặc sửa ngày; thêm / sửa khung nghỉ của một ngày.
type DayModalState = { day?: ConferenceDay; dayNumber?: number };
type BreakModalState = { day: ConferenceDay; dayNumber: number; breakSlot?: BreakSlot };

export function ConferenceDaysPage() {
  const { t, i18n } = useTranslation();
  const { message, modal } = App.useApp();
  const conferenceId = useConferenceIdParam();
  const conferenceQuery = useConference(conferenceId);
  const deleteDay = useDeleteDay(conferenceId);
  const deleteBreak = useDeleteBreak(conferenceId);
  const [dayModal, setDayModal] = useState<DayModalState | null>(null);
  const [breakModal, setBreakModal] = useState<BreakModalState | null>(null);
  const conference = conferenceQuery.data;

  if (!conference) {
    return (
      <ConferenceQueryFallback
        error={conferenceQuery.error}
        onRetry={() => void conferenceQuery.refetch()}
      />
    );
  }

  // ---------- XÓA ----------

  // Hỏi xác nhận, nêu số khung nghỉ, voucher và khoảng giờ rảnh bị xóa theo (BR25, BR94).
  function confirmDeleteDay(day: ConferenceDay, dayNumber: number) {
    modal.confirm({
      title: t("days.deleteDayTitle", {
        number: dayNumber,
        date: formatDate(day.date, i18n.language),
      }),
      content: getDeleteDayWarning(day),
      okText: t("common.delete"),
      cancelText: t("common.cancel"),
      okButtonProps: { danger: true },
      onOk: async () => {
        try {
          await deleteDay.mutateAsync(day.id);
          void message.success(t("days.dayDeleted"));
        } catch (failure) {
          void message.error(getErrorMessage(t, failure));
        }
      },
    });
  }

  function getDeleteDayWarning(day: ConferenceDay) {
    const parts = [];

    if (day.breaks.length > 0) {
      parts.push(t("days.deleteDayBreaks", { count: day.breaks.length }));
    }

    let voucherCount = 0;
    for (const breakSlot of day.breaks) {
      voucherCount += breakSlot.voucherCount;
    }

    if (voucherCount > 0) {
      parts.push(t("days.deleteDayVouchers", { count: voucherCount }));
    }

    if (day.availabilityCount > 0) {
      parts.push(t("days.deleteDayAvailabilities", { count: day.availabilityCount }));
    }

    if (day.publishedSessionCount > 0) {
      parts.push(t("days.deleteDayScheduled", { count: day.publishedSessionCount }));
    }

    if (parts.length === 0) {
      return t("days.deleteDayNothing");
    }

    return t("days.deleteDayWarning", { items: parts.join(t("days.and")) });
  }

  async function removeBreak(day: ConferenceDay, breakSlot: BreakSlot) {
    try {
      await deleteBreak.mutateAsync({ dayId: day.id, breakId: breakSlot.id });
      void message.success(t("days.breakDeleted"));
    } catch (failure) {
      void message.error(getErrorMessage(t, failure));
    }
  }

  return (
    <>
      <PageHeader
        title={t("days.title")}
        extra={
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setDayModal({})}>
            {t("days.addDay")}
          </Button>
        }
      />

      <Flex vertical gap="middle">
        {/* Nhắc quy tắc xếp lịch */}
        <Alert type="info" showIcon message={t("days.hint")} />

        {/* Mỗi ngày một thẻ (backend đã sắp theo ngày) */}
        {conference.days.map((day, index) => (
          <DayCard
            key={day.id}
            day={day}
            dayNumber={index + 1}
            canDelete={conference.days.length > 1}
            onEditDay={() => setDayModal({ day, dayNumber: index + 1 })}
            onDeleteDay={() => confirmDeleteDay(day, index + 1)}
            onAddBreak={() => setBreakModal({ day, dayNumber: index + 1 })}
            onEditBreak={(breakSlot) => setBreakModal({ day, dayNumber: index + 1, breakSlot })}
            onDeleteBreak={(breakSlot) => removeBreak(day, breakSlot)}
          />
        ))}
      </Flex>

      {/* Hộp thêm / sửa ngày */}
      {dayModal && (
        <DayFormModal
          conferenceId={conferenceId}
          day={dayModal.day}
          dayNumber={dayModal.dayNumber}
          onClose={() => setDayModal(null)}
        />
      )}

      {/* Hộp thêm / sửa khung nghỉ */}
      {breakModal && (
        <BreakFormModal
          conferenceId={conferenceId}
          day={breakModal.day}
          dayNumber={breakModal.dayNumber}
          breakSlot={breakModal.breakSlot}
          onClose={() => setBreakModal(null)}
        />
      )}
    </>
  );
}
