// SchedulePage.tsx — trang Lịch (/manage/conferences/:conferenceId/schedule, cần Schedule.Manage):
// thanh công cụ (chọn bản, Các bản, Chạy xếp lịch, Xếp lại, Công bố), thông báo theo trạng thái bản, dải chỉ số,
// lưới + cột chưa xếp (ScheduleBoard). Bản đang xem nằm trên địa chỉ (?version=).
import { useState } from "react";
import { Alert, Button, Card, Flex, Grid, Select, Spin, Tooltip, Typography } from "antd";
import { CaretRightOutlined, HistoryOutlined, RedoOutlined, SendOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { PageHeader } from "@/components/PageHeader";
import { ConferenceQueryFallback } from "@/features/conferences/components/ConferenceQueryFallback";
import { useConference } from "@/features/conferences/hooks/useConference";
import { useConferenceIdParam } from "@/features/conferences/hooks/useConferenceIdParam";
import { useConferenceStats } from "@/features/conferences/hooks/useConferenceStats";
import { ScheduleBoard } from "../components/ScheduleBoard";
import { ScheduleEmptyCard } from "../components/ScheduleEmptyCard";
import { ScheduleMetricsBar } from "../components/ScheduleMetricsBar";
import { PublishModal } from "../components/PublishModal";
import { RescheduleModal } from "../components/RescheduleModal";
import { RunScheduleModal } from "../components/RunScheduleModal";
import { VersionsDrawer } from "../components/VersionsDrawer";
import { useScheduleVersion, useScheduleVersions } from "../hooks/useScheduleVersions";
import { useSelectedVersionId } from "../hooks/useSelectedVersionId";
import { getPublishedProblemsText, getVersionLabel } from "../scheduleText";
import type { ScheduleVersionDetail } from "../types";

type OpenPanel = "run" | "reschedule" | "publish" | "versions" | null;

export function SchedulePage() {
  const { t } = useTranslation();
  const screens = Grid.useBreakpoint();
  const conferenceId = useConferenceIdParam();
  const conferenceQuery = useConference(conferenceId);
  const stats = useConferenceStats(conferenceId);
  const versionsQuery = useScheduleVersions(conferenceId);
  const { selectedVersionId, selectVersion } = useSelectedVersionId(versionsQuery.data);
  const detailQuery = useScheduleVersion(conferenceId, selectedVersionId);
  const [openPanel, setOpenPanel] = useState<OpenPanel>(null);
  const conference = conferenceQuery.data;
  const versionList = versionsQuery.data;

  if (!conference || !versionList) {
    return (
      <ConferenceQueryFallback
        error={conferenceQuery.error ?? versionsQuery.error}
        onRetry={() => {
          void conferenceQuery.refetch();
          void versionsQuery.refetch();
        }}
      />
    );
  }

  // ---------- ĐIỀU KIỆN THAO TÁC ----------

  // BR62: chạy / xếp lại khi đã đóng đăng ký hoặc đã công bố; đã kết thúc thì chỉ xem (BR82).
  const canSchedule =
    conference.status === "RegistrationClosed" || conference.status === "Scheduled";
  const isRunning = versionList.runningVersionId !== null;
  const nextNumber = (versionList.items[0]?.number ?? 0) + 1;
  const detail = detailQuery.data;
  const hasPlacements = detail?.items.some((item) => item.placement !== null) ?? false;
  const canReschedule =
    canSchedule &&
    !isRunning &&
    detail !== undefined &&
    detail.status !== "Running" &&
    detail.status !== "Failed" &&
    hasPlacements;
  const isEditable = detail?.status === "Draft" && conference.status !== "Finished";

  let scheduleBlockedText: string | null = null;
  if (!canSchedule) {
    scheduleBlockedText =
      conference.status === "Finished"
        ? t("schedule.toolbar.finished")
        : t("schedule.toolbar.notClosed");
  } else if (isRunning) {
    scheduleBlockedText = t("schedule.toolbar.running");
  }

  const runModal = openPanel === "run" && (
    <RunScheduleModal
      conferenceId={conferenceId}
      nextNumber={nextNumber}
      hasPublishedVersion={versionList.publishedVersionId !== null}
      onClose={() => setOpenPanel(null)}
      onStarted={selectVersion}
    />
  );

  // Chưa có bản nào
  if (versionList.items.length === 0) {
    return (
      <>
        <PageHeader title={t("schedule.title")} />
        <ScheduleEmptyCard
          isRegistrationClosed={canSchedule}
          stats={stats}
          canRun={canSchedule && !isRunning}
          onRun={() => setOpenPanel("run")}
        />
        {runModal}
      </>
    );
  }

  return (
    <>
      <PageHeader title={t("schedule.title")} />

      {/* Thanh công cụ */}
      <Flex justify="space-between" gap="small" wrap style={{ marginBottom: 16 }}>
        <Flex gap="small" wrap>
          <Select
            aria-label={t("schedule.toolbar.version")}
            value={selectedVersionId}
            onChange={selectVersion}
            options={versionList.items.map((version) => ({
              value: version.id,
              label: getVersionLabel(t, version),
            }))}
            style={{ minWidth: 280 }}
          />
          <Button icon={<HistoryOutlined />} onClick={() => setOpenPanel("versions")}>
            {t("schedule.toolbar.versions")}
          </Button>
        </Flex>
        <Flex gap="small" wrap>
          <Tooltip title={scheduleBlockedText}>
            <Button
              icon={<CaretRightOutlined />}
              disabled={scheduleBlockedText !== null}
              onClick={() => setOpenPanel("run")}
            >
              {t("schedule.toolbar.run")}
            </Button>
          </Tooltip>
          <Tooltip title={scheduleBlockedText}>
            <Button
              type={detail?.status === "Draft" ? "default" : "primary"}
              icon={<RedoOutlined />}
              disabled={!canReschedule}
              onClick={() => setOpenPanel("reschedule")}
            >
              {t("schedule.toolbar.reschedule")}
            </Button>
          </Tooltip>
          {isEditable && (
            <Button
              type="primary"
              icon={<SendOutlined />}
              disabled={!canSchedule}
              onClick={() => setOpenPanel("publish")}
            >
              {t("schedule.toolbar.publish")}
            </Button>
          )}
        </Flex>
      </Flex>

      {/* Nội dung theo trạng thái bản đang xem */}
      {!detail && <Spin />}
      {detail && (
        <VersionBody
          conferenceId={conferenceId}
          detail={detail}
          isEditable={isEditable}
          isNarrow={!screens.md}
          canReschedule={canReschedule}
          onReschedule={() => setOpenPanel("reschedule")}
        />
      )}

      {/* Hộp, ngăn */}
      {runModal}
      {openPanel === "reschedule" && detail && (
        <RescheduleModal
          conferenceId={conferenceId}
          baseVersion={detail}
          onClose={() => setOpenPanel(null)}
          onStarted={selectVersion}
        />
      )}
      {openPanel === "publish" && detail && (
        <PublishModal
          conferenceId={conferenceId}
          version={detail}
          onClose={() => setOpenPanel(null)}
        />
      )}
      {openPanel === "versions" && (
        <VersionsDrawer
          conferenceId={conferenceId}
          versionList={versionList}
          onOpenVersion={(versionId) => {
            selectVersion(versionId);
            setOpenPanel(null);
          }}
          onClose={() => setOpenPanel(null)}
        />
      )}
    </>
  );
}

// ---------- THÂN TRANG CỦA MỘT BẢN ----------

type VersionBodyProps = {
  conferenceId: string;
  detail: ScheduleVersionDetail;
  isEditable: boolean;
  isNarrow: boolean;
  canReschedule: boolean;
  onReschedule: () => void;
};

function VersionBody({
  conferenceId,
  detail,
  isEditable,
  isNarrow,
  canReschedule,
  onReschedule,
}: VersionBodyProps) {
  const { t } = useTranslation();

  // Đang chạy: chờ job (trang hỏi lại mỗi 2 giây)
  if (detail.status === "Running") {
    return (
      <Card>
        <Flex gap="middle" align="center">
          <Spin />
          <Flex vertical>
            <Typography.Text strong>
              {t("schedule.running.title", {
                number: detail.number,
                method: t(`schedule.methods.${detail.method}`),
              })}
            </Typography.Text>
            <Typography.Text type="secondary">{t("schedule.running.description")}</Typography.Text>
          </Flex>
        </Flex>
      </Card>
    );
  }

  if (detail.status === "Failed") {
    return <Alert type="error" showIcon message={t("schedule.failed")} />;
  }

  // Thông báo theo trạng thái
  let unplacedCount = 0;
  for (const item of detail.items) {
    if (!item.placement) {
      unplacedCount++;
    }
  }
  const hasIssues = detail.violations.length > 0 || unplacedCount > 0;

  let notice = null;
  if (detail.status === "Published" && hasIssues) {
    notice = (
      <Alert
        type="warning"
        showIcon
        message={t("schedule.notices.stale", {
          problems: getPublishedProblemsText(t, detail.violations.length, unplacedCount),
        })}
        action={
          canReschedule && (
            <Button size="small" type="primary" onClick={onReschedule}>
              {t("schedule.toolbar.reschedule")}
            </Button>
          )
        }
      />
    );
  } else if (detail.status === "Published") {
    notice = <Alert type="info" showIcon message={t("schedule.notices.published")} />;
  } else if (detail.status === "Superseded") {
    notice = <Alert type="info" showIcon message={t("schedule.notices.superseded")} />;
  } else if (detail.baseNumber !== null && detail.metrics && detail.publishCheck) {
    notice = (
      <Alert
        type="info"
        showIcon
        message={t("schedule.notices.rescheduled", {
          number: detail.number,
          base: detail.baseNumber,
          moved: detail.metrics.disruptedCount ?? 0,
          violations: detail.metrics.violationCount,
          recipients: detail.publishCheck.recipientCount,
        })}
      />
    );
  }

  return (
    <Flex vertical gap="middle">
      {notice}
      {detail.metrics && (
        <ScheduleMetricsBar
          metrics={detail.metrics}
          durationMs={detail.durationMs}
          baseNumber={detail.baseNumber}
        />
      )}
      <ScheduleBoard
        conferenceId={conferenceId}
        detail={detail}
        isEditable={isEditable}
        isNarrow={isNarrow}
      />
    </Flex>
  );
}
