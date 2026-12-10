// VersionsDrawer.tsx — ngăn "Các bản lịch": bảng so sánh các lần chạy (số bản, trạng thái, phương pháp, trọng số,
// C, B, S, f, phiên đã xếp, thời gian chạy, lúc tạo / công bố). Bấm "Mở" → xem bản đó trên lưới;
// bản nháp / lỗi xóa được (BR66). Số là lúc lưu gần nhất.
import { App, Button, Drawer, Popconfirm, Space, Table, Tag, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { fromVenueIso } from "@/features/conferences/venueTime";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useDeleteScheduleVersion } from "../hooks/useScheduleMutations";
import { formatDecimal, formatDuration, versionStatusColors } from "../scheduleText";
import type { ScheduleVersionList, ScheduleVersionListItem } from "../types";

type VersionsDrawerProps = {
  conferenceId: string;
  versionList: ScheduleVersionList;
  onOpenVersion: (versionId: string) => void;
  onClose: () => void;
};

export function VersionsDrawer({
  conferenceId,
  versionList,
  onOpenVersion,
  onClose,
}: VersionsDrawerProps) {
  const { t, i18n } = useTranslation();
  const { message } = App.useApp();
  const deleteVersion = useDeleteScheduleVersion(conferenceId);
  const language = i18n.language;

  async function remove(version: ScheduleVersionListItem) {
    try {
      await deleteVersion.mutateAsync(version.id);
      void message.success(t("schedule.versions.deleted", { number: version.number }));
    } catch (failure) {
      void message.error(getErrorMessage(t, failure));
    }
  }

  function formatWeights(version: ScheduleVersionListItem) {
    const { conflict, load, waste } = version.weights;

    return [conflict, load, waste].map((weight) => formatDecimal(weight, language)).join(" / ");
  }

  return (
    <Drawer open title={t("schedule.versions.title")} width={1040} onClose={onClose}>
      <Table<ScheduleVersionListItem>
        rowKey="id"
        size="small"
        pagination={false}
        scroll={{ x: "max-content" }}
        dataSource={versionList.items}
        columns={[
          {
            key: "number",
            title: t("schedule.versions.number"),
            render: (_, version) => (
              <Typography.Text strong>
                {t("schedule.versionNumber", { number: version.number })}
              </Typography.Text>
            ),
          },
          {
            key: "status",
            title: t("schedule.versions.status"),
            render: (_, version) => (
              <Tag color={versionStatusColors[version.status]}>
                {t(`schedule.status.${version.status}`)}
              </Tag>
            ),
          },
          {
            key: "method",
            title: t("schedule.versions.method"),
            render: (_, version) => (
              <span style={{ whiteSpace: "nowrap" }}>
                {t(`schedule.methods.${version.method}`)}
                {version.baseNumber !== null && (
                  <Typography.Text type="secondary"> ← {version.baseNumber}</Typography.Text>
                )}
              </span>
            ),
          },
          { key: "weights", title: "w₁ / w₂ / w₃", render: (_, version) => formatWeights(version) },
          {
            key: "conflicts",
            title: "C",
            align: "right",
            render: (_, version) => version.conflictCount ?? "—",
          },
          {
            key: "load",
            title: "B",
            align: "right",
            render: (_, version) => formatDecimal(version.loadStdDev, language),
          },
          {
            key: "waste",
            title: "S",
            align: "right",
            render: (_, version) => version.wastedSeats ?? "—",
          },
          {
            key: "objective",
            title: "f",
            align: "right",
            render: (_, version) => formatDecimal(version.objective, language),
          },
          {
            key: "placed",
            title: t("schedule.versions.placed"),
            align: "right",
            render: (_, version) =>
              version.sessionCount > 0 ? `${version.placedCount}/${version.sessionCount}` : "—",
          },
          {
            key: "duration",
            title: t("schedule.versions.duration"),
            align: "right",
            render: (_, version) =>
              version.durationMs === null ? "—" : formatDuration(version.durationMs, language),
          },
          {
            key: "time",
            title: t("schedule.versions.time"),
            render: (_, version) => (
              <Typography.Text type="secondary" style={{ whiteSpace: "nowrap" }}>
                {fromVenueIso(version.publishedAt ?? version.createdAt).format("HH:mm DD/MM")}
              </Typography.Text>
            ),
          },
          {
            key: "actions",
            title: t("common.actions"),
            align: "right",
            render: (_, version) => (
              <Space size={0}>
                <Button type="link" onClick={() => onOpenVersion(version.id)}>
                  {t("schedule.versions.open")}
                </Button>
                {(version.status === "Draft" || version.status === "Failed") && (
                  <Popconfirm
                    title={t("schedule.versions.deleteTitle", { number: version.number })}
                    okText={t("common.delete")}
                    cancelText={t("common.cancel")}
                    okButtonProps={{ danger: true }}
                    onConfirm={() => remove(version)}
                  >
                    <Button type="link" danger>
                      {t("common.delete")}
                    </Button>
                  </Popconfirm>
                )}
              </Space>
            ),
          },
        ]}
      />
      <Typography.Paragraph type="secondary" style={{ marginTop: 12 }}>
        {t("schedule.versions.note")}
      </Typography.Paragraph>
    </Drawer>
  );
}
