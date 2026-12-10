// ConferenceOverviewPage.tsx — trang Tổng quan (/manage/conferences/:conferenceId):
// tên + trạng thái, nút xóa (chỉ khi Nháp), thẻ Đăng ký tham dự (G4), thẻ Lịch (G5), 4 số liệu và form sửa thông tin.
import { useState } from "react";
import { Button, Flex } from "antd";
import { DeleteOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { PageHeader } from "@/components/PageHeader";
import { useAuthSession } from "@/features/auth/hooks/useAuthSession";
import { hasPermission, Permissions } from "@/features/auth/permissions";
import { ScheduleOverviewCard } from "@/features/schedule/components/ScheduleOverviewCard";
import { getConferenceName } from "../conferenceName";
import { ConferenceDetailsForm } from "../components/ConferenceDetailsForm";
import { ConferenceQueryFallback } from "../components/ConferenceQueryFallback";
import { ConferenceStatsRow } from "../components/ConferenceStatsRow";
import { ConferenceStatusTag } from "../components/ConferenceStatusTag";
import { DeleteConferenceModal } from "../components/DeleteConferenceModal";
import { RegistrationCard } from "../components/RegistrationCard";
import { useConference } from "../hooks/useConference";
import { useConferenceIdParam } from "../hooks/useConferenceIdParam";
import { useConferenceStats } from "../hooks/useConferenceStats";

export function ConferenceOverviewPage() {
  const { t, i18n } = useTranslation();
  const conferenceId = useConferenceIdParam();
  const conferenceQuery = useConference(conferenceId);
  const stats = useConferenceStats(conferenceId);
  const session = useAuthSession();
  const [isDeleteOpen, setIsDeleteOpen] = useState(false);
  const conference = conferenceQuery.data;

  if (!conference) {
    return (
      <ConferenceQueryFallback
        error={conferenceQuery.error}
        onRetry={() => void conferenceQuery.refetch()}
      />
    );
  }

  return (
    <>
      {/* Tên, trạng thái, nút xóa (BR24: chỉ khi Nháp) */}
      <PageHeader
        title={getConferenceName(conference, i18n.language)}
        tags={<ConferenceStatusTag status={conference.status} />}
        extra={
          conference.status === "Draft" && (
            <Button danger icon={<DeleteOutlined />} onClick={() => setIsDeleteOpen(true)}>
              {t("conferences.overview.delete")}
            </Button>
          )
        }
      />

      <Flex vertical gap="large">
        {/* Mở / gia hạn / đóng đăng ký */}
        <RegistrationCard conference={conference} sessionCount={stats?.sessionCount} />

        {/* Xếp lịch (G5) */}
        {hasPermission(session?.user, Permissions.ScheduleManage) && (
          <ScheduleOverviewCard conference={conference} />
        )}

        {/* Số liệu */}
        <ConferenceStatsRow stats={stats} />

        {/* Form sửa thông tin. Mở / gia hạn / đóng đăng ký đổi hạn và trạng thái → vẽ lại form với giá trị
            mới; nếu không, ô hạn (đã khóa) còn giữ hạn cũ và lần lưu sau bị backend từ chối (BR46). */}
        <ConferenceDetailsForm
          key={`${conference.status}-${conference.registrationCloseAt}`}
          conference={conference}
        />
      </Flex>

      {/* Hộp xác nhận xóa */}
      {isDeleteOpen && (
        <DeleteConferenceModal
          conference={conference}
          stats={stats}
          onClose={() => setIsDeleteOpen(false)}
        />
      )}
    </>
  );
}
