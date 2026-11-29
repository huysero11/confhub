// MyAvailabilityPage.tsx — trang Khai giờ rảnh (/me/speaking/:conferenceId/availability, Shell B, cần
// đăng nhập — UC07). Dùng lại AvailabilityEditor của BTC (T3.6) với API của diễn giả. Tên hội nghị và
// phiên đã nhận dài nhất lấy từ lời mời của tôi (cùng cache với màn Lời mời trình bày).
import { Alert, App, Breadcrumb, Button, Flex, Result, Skeleton, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { Link, useNavigate } from "react-router";
import { PageHeader } from "@/components/PageHeader";
import { getErrorMessage } from "@/i18n/errorMessage";
import { isApiError } from "@/lib/apiError";
import { getConferenceName } from "@/features/conferences/conferenceName";
import { useConferenceIdParam } from "@/features/conferences/hooks/useConferenceIdParam";
import { AvailabilityEditor } from "@/features/speakers/components/AvailabilityEditor";
import type { AvailabilityRequest } from "@/features/speakers/types";
import { useMyAvailability, useUpdateMyAvailability } from "../hooks/useMyAvailability";
import { useMyInvitations } from "../hooks/useMyInvitations";
import type { MyConferenceInvitations } from "../types";

const invitationsPath = "/me/speaking";

export function MyAvailabilityPage() {
  const { t, i18n } = useTranslation();
  const { message } = App.useApp();
  const navigate = useNavigate();
  const conferenceId = useConferenceIdParam();
  const availabilityQuery = useMyAvailability(conferenceId);
  const updateAvailability = useUpdateMyAvailability(conferenceId);
  const invitationsQuery = useMyInvitations();
  const availability = availabilityQuery.data;
  const conference = findConference(invitationsQuery.data ?? [], conferenceId);
  const longestAcceptedMinutes = conference ? getLongestAcceptedMinutes(conference) : 0;

  // ---------- LƯU ----------

  // Không có cảnh báo → về danh sách; có cảnh báo BR40 → ở lại để đọc (editor hiện cảnh báo).
  function save(request: AvailabilityRequest) {
    updateAvailability.mutate(request, {
      onSuccess: (saved) => {
        void message.success(t("availability.saved"));
        if (saved.warnings.length === 0) {
          void navigate(invitationsPath);
        }
      },
    });
  }

  // ---------- NỘI DUNG ----------

  // Helper của MyAvailabilityPage (cùng file): đang tải / không có lời mời phù hợp / lỗi khác / khung khai.
  function renderContent() {
    if (!availability && !availabilityQuery.error) {
      return <Skeleton active />;
    }

    // 404: không có lời mời chờ / đã nhận trong hội nghị, hoặc hội nghị không tồn tại (UC07 E4)
    if (
      !availability &&
      isApiError(availabilityQuery.error) &&
      availabilityQuery.error.status === 404
    ) {
      return (
        <Result
          status="404"
          title={t("speaking.availability.notFoundTitle")}
          subTitle={t("speaking.availability.notFoundSubtitle")}
          extra={
            <Button type="primary" onClick={() => void navigate(invitationsPath)}>
              {t("speaking.availability.backToInvitations")}
            </Button>
          }
        />
      );
    }

    if (!availability) {
      return (
        <Alert
          type="error"
          showIcon
          message={getErrorMessage(t, availabilityQuery.error)}
          action={
            <Button size="small" onClick={() => void availabilityQuery.refetch()}>
              {t("speaking.retry")}
            </Button>
          }
        />
      );
    }

    return (
      <Flex vertical gap="middle">
        <Alert
          type="warning"
          showIcon
          message={
            longestAcceptedMinutes > 0
              ? `${t("speaking.availability.unavailableRule")} ${t(
                  "speaking.availability.longestSession",
                  { minutes: longestAcceptedMinutes },
                )}`
              : t("speaking.availability.unavailableRule")
          }
        />
        <AvailabilityEditor
          availability={availability}
          isSaving={updateAvailability.isPending}
          saveError={updateAvailability.error}
          onSave={save}
          onCancel={() => void navigate(invitationsPath)}
        />
        <Typography.Text type="secondary">{t("speaking.availability.note")}</Typography.Text>
      </Flex>
    );
  }

  // Đường dẫn: Lời mời trình bày / {tên hội nghị} (chưa có tên thì chỉ mục đầu)
  const breadcrumbItems = [{ title: <Link to={invitationsPath}>{t("speaking.title")}</Link> }];
  if (conference) {
    breadcrumbItems.push({ title: <>{getConferenceName(conference, i18n.language)}</> });
  }

  return (
    <>
      <Breadcrumb items={breadcrumbItems} />
      <PageHeader title={t("availability.title")} />
      {renderContent()}
    </>
  );
}

// ---------- TÌM TRONG LỜI MỜI CỦA TÔI ----------

// Helper của MyAvailabilityPage (cùng file): thẻ hội nghị đang khai trong danh sách lời mời.
function findConference(
  conferences: MyConferenceInvitations[],
  conferenceId: string,
): MyConferenceInvitations | null {
  for (const conference of conferences) {
    if (conference.conferenceId === conferenceId) {
      return conference;
    }
  }

  return null;
}

// Helper của MyAvailabilityPage (cùng file): thời lượng phiên dài nhất tôi đã nhận lời (0 = chưa nhận).
function getLongestAcceptedMinutes(conference: MyConferenceInvitations): number {
  let longestMinutes = 0;
  for (const invitation of conference.sessions) {
    if (invitation.myStatus === "Accepted" && invitation.durationMinutes > longestMinutes) {
      longestMinutes = invitation.durationMinutes;
    }
  }

  return longestMinutes;
}
