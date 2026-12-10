// ScheduleOverviewCard.tsx — thẻ "Lịch" ở trang Tổng quan: tóm tắt tình trạng xếp lịch và nút mở trang Lịch.
// Chưa đóng đăng ký → chưa chạy được; chưa có bản → mời chạy; đã công bố → bản nào, lúc nào (có vi phạm do dữ liệu
// đổi thì cảnh báo — BR78); còn lại → bản nháp mới nhất.
import { Alert, Button, Card, Flex, Tag, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";
import { fromVenueIso } from "@/features/conferences/venueTime";
import type { ConferenceDetail } from "@/features/conferences/types";
import { usePublishedScheduleIssues } from "../hooks/usePublishedScheduleIssues";
import { useScheduleVersions } from "../hooks/useScheduleVersions";
import { getPublishedProblemsText } from "../scheduleText";
import type { ScheduleVersionListItem } from "../types";

type ScheduleOverviewCardProps = {
  conference: ConferenceDetail;
};

export function ScheduleOverviewCard({ conference }: ScheduleOverviewCardProps) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const versionsQuery = useScheduleVersions(conference.id);
  const publishedIssues = usePublishedScheduleIssues(conference.id);
  const versionList = versionsQuery.data;
  const schedulePath = `/manage/conferences/${conference.id}/schedule`;
  const isRegistrationOpen =
    conference.status === "Draft" || conference.status === "RegistrationOpen";

  // ---------- CHỌN NỘI DUNG ----------

  let publishedVersion: ScheduleVersionListItem | null = null;
  let latestDraft: ScheduleVersionListItem | null = null;
  for (const version of versionList?.items ?? []) {
    if (version.status === "Published") {
      publishedVersion = version;
    }
    if (version.status === "Draft" && latestDraft === null) {
      latestDraft = version;
    }
  }

  let body = null;
  if (isRegistrationOpen) {
    body = (
      <Typography.Text>
        {t("schedule.overview.notClosed", {
          deadline: fromVenueIso(conference.registrationCloseAt).format("HH:mm DD/MM/YYYY"),
        })}
      </Typography.Text>
    );
  } else if (versionList && versionList.items.length === 0) {
    body = <Typography.Text>{t("schedule.overview.none")}</Typography.Text>;
  } else if (publishedIssues?.hasIssues) {
    body = (
      <Alert
        type="warning"
        showIcon
        message={t("schedule.overview.stale", {
          problems: getPublishedProblemsText(
            t,
            publishedIssues.violationCount,
            publishedIssues.unplacedCount,
          ),
        })}
      />
    );
  } else if (publishedVersion) {
    body = (
      <Alert
        type="success"
        showIcon
        message={t("schedule.overview.published", {
          number: publishedVersion.number,
          time: fromVenueIso(publishedVersion.publishedAt ?? publishedVersion.createdAt).format(
            "HH:mm DD/MM/YYYY",
          ),
          placed: publishedVersion.placedCount,
          total: publishedVersion.sessionCount,
          conflicts: publishedVersion.conflictCount ?? 0,
        })}
      />
    );
  } else if (latestDraft) {
    body = (
      <Typography.Text>
        {t("schedule.overview.draft", {
          number: latestDraft.number,
          method: t(`schedule.methods.${latestDraft.method}`),
          placed: latestDraft.placedCount,
          total: latestDraft.sessionCount,
          conflicts: latestDraft.conflictCount ?? 0,
        })}
      </Typography.Text>
    );
  } else if (versionList?.runningVersionId) {
    body = <Typography.Text>{t("schedule.overview.running")}</Typography.Text>;
  }

  return (
    <Card
      title={t("schedule.overview.title")}
      extra={publishedVersion && <Tag color="success">{t("schedule.status.Published")}</Tag>}
    >
      <Flex vertical gap="middle" align="flex-start">
        {body}
        {!isRegistrationOpen && (
          <Button onClick={() => void navigate(schedulePath)}>{t("schedule.overview.open")}</Button>
        )}
      </Flex>
    </Card>
  );
}
