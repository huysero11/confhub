// ScheduleMetricsBar.tsx — dải 6 chỉ số dưới thanh công cụ (= chỉ số của chương đánh giá, BR68):
// xung đột nguyện vọng, vi phạm, phiên đã xếp, người không mất phiên nào, lấp đầy phòng, thời gian chạy
// (bản xếp lại thêm "N phiên bị dời so với Bản M").
import type { ReactNode } from "react";
import { Card, Col, Flex, Row, Typography, theme } from "antd";
import { useTranslation } from "react-i18next";
import { formatDuration, formatPercent } from "../scheduleText";
import type { ScheduleMetrics } from "../types";

type ScheduleMetricsBarProps = {
  metrics: ScheduleMetrics;
  durationMs: number | null;
  baseNumber: number | null;
};

export function ScheduleMetricsBar({ metrics, durationMs, baseNumber }: ScheduleMetricsBarProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();

  let disruptedText: string | null = null;
  if (metrics.disruptedCount !== null) {
    disruptedText = t("schedule.metrics.disrupted", {
      count: metrics.disruptedCount,
      number: baseNumber ?? "?",
    });
  }

  const isAllPlaced = metrics.placedCount === metrics.sessionCount;

  return (
    <Row gutter={[12, 12]}>
      <MetricCell value={metrics.conflictCount} label={t("schedule.metrics.conflicts")} />
      <MetricCell
        value={metrics.violationCount}
        label={t("schedule.metrics.violations")}
        color={metrics.violationCount > 0 ? token.colorError : token.colorSuccess}
      />
      <MetricCell
        value={`${metrics.placedCount}/${metrics.sessionCount}`}
        label={t("schedule.metrics.placed")}
        color={isAllPlaced ? token.colorSuccess : token.colorWarning}
      />
      <MetricCell
        value={formatPercent(metrics.noLossAttendeeRate, i18n.language)}
        label={t("schedule.metrics.noLoss")}
      />
      <MetricCell
        value={formatPercent(metrics.roomFillRate, i18n.language)}
        label={t("schedule.metrics.fillRate")}
      />
      <MetricCell
        value={durationMs === null ? "—" : formatDuration(durationMs, i18n.language)}
        label={t("schedule.metrics.duration")}
        sub={disruptedText}
      />
    </Row>
  );
}

// ---------- MỘT Ô SỐ LIỆU ----------

type MetricCellProps = {
  value: ReactNode;
  label: string;
  color?: string;
  sub?: string | null;
};

function MetricCell({ value, label, color, sub }: MetricCellProps) {
  const { token } = theme.useToken();

  return (
    <Col xs={12} md={8} xl={4}>
      <Card size="small" style={{ height: "100%" }}>
        <Flex vertical>
          <Typography.Text strong style={{ fontSize: token.fontSizeHeading3, color }}>
            {value}
          </Typography.Text>
          <Typography.Text type="secondary">{label}</Typography.Text>
          {sub && (
            <Typography.Text style={{ fontSize: token.fontSizeSM, color: token.colorPrimary }}>
              ↺ {sub}
            </Typography.Text>
          )}
        </Flex>
      </Card>
    </Col>
  );
}
