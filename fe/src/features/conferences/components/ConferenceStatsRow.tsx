// ConferenceStatsRow.tsx — hàng 4 số liệu ở màn Tổng quan: ngày, phòng · chỗ, phiên · cần xem,
// diễn giả nhận lời / được mời. Chưa tải xong thì hiện dấu gạch.
import { Col, Row, theme } from "antd";
import { useTranslation } from "react-i18next";
import { StatCard } from "@/components/StatCard";
import type { ConferenceStats } from "../hooks/useConferenceStats";

type ConferenceStatsRowProps = {
  stats: ConferenceStats | null;
};

export function ConferenceStatsRow({ stats }: ConferenceStatsRowProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();

  // 4 ô: số to + chữ mô tả (có số phụ)
  const items = [
    {
      key: "days",
      value: stats?.dayCount,
      label: t("conferences.overview.days"),
    },
    {
      key: "rooms",
      value: stats?.roomCount,
      label: t("conferences.overview.rooms", { seats: stats?.seatCount ?? "–" }),
    },
    {
      key: "sessions",
      value: stats?.sessionCount,
      label: t("conferences.overview.sessions", { count: stats?.sessionWithWarningCount ?? 0 }),
    },
    {
      key: "speakers",
      value: stats ? `${stats.acceptedSpeakerCount}/${stats.invitedSpeakerCount}` : undefined,
      label: t("conferences.overview.speakers"),
    },
  ];

  return (
    <Row gutter={[token.marginMD, token.marginMD]}>
      {items.map((item) => (
        <Col key={item.key} xs={12} lg={6}>
          <StatCard value={item.value ?? "–"} label={item.label} />
        </Col>
      ))}
    </Row>
  );
}
