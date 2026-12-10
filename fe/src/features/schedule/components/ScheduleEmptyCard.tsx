// ScheduleEmptyCard.tsx — thẻ khi hội nghị chưa có bản lịch nào (UC15 bước 1): điều kiện chạy (đã đóng đăng ký,
// số phòng, số phiên) và nút "Chạy xếp lịch".
import { Button, Card, Flex, Typography, theme } from "antd";
import { CaretRightOutlined, CheckCircleFilled, ExclamationCircleFilled } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import type { ConferenceStats } from "@/features/conferences/hooks/useConferenceStats";

type ScheduleEmptyCardProps = {
  isRegistrationClosed: boolean;
  stats: ConferenceStats | null;
  canRun: boolean;
  onRun: () => void;
};

export function ScheduleEmptyCard({
  isRegistrationClosed,
  stats,
  canRun,
  onRun,
}: ScheduleEmptyCardProps) {
  const { t } = useTranslation();

  return (
    <Card>
      <Flex vertical gap="middle" align="flex-start">
        <Typography.Title level={4} style={{ margin: 0 }}>
          {t("schedule.empty.title")}
        </Typography.Title>
        <Typography.Text type="secondary" style={{ maxWidth: 640 }}>
          {t("schedule.empty.description")}
        </Typography.Text>

        {/* Điều kiện chạy (BR62) */}
        <Flex vertical gap="small">
          <ConditionLine isOk={isRegistrationClosed}>
            {t(isRegistrationClosed ? "schedule.empty.closed" : "schedule.empty.notClosed")}
          </ConditionLine>
          {stats && (
            <ConditionLine isOk={stats.roomCount > 0}>
              {t("schedule.empty.rooms", { count: stats.roomCount })}
            </ConditionLine>
          )}
          {stats && (
            <ConditionLine isOk={stats.sessionCount > 0}>
              {t("schedule.empty.sessions", { count: stats.sessionCount })}
            </ConditionLine>
          )}
        </Flex>

        <Button type="primary" icon={<CaretRightOutlined />} disabled={!canRun} onClick={onRun}>
          {t("schedule.toolbar.run")}
        </Button>
      </Flex>
    </Card>
  );
}

// ---------- MỘT DÒNG ĐIỀU KIỆN ----------

type ConditionLineProps = {
  isOk: boolean;
  children: string;
};

function ConditionLine({ isOk, children }: ConditionLineProps) {
  const { token } = theme.useToken();

  return (
    <Flex gap="small" align="center">
      {isOk ? (
        <CheckCircleFilled style={{ color: token.colorSuccess }} />
      ) : (
        <ExclamationCircleFilled style={{ color: token.colorWarning }} />
      )}
      <Typography.Text>{children}</Typography.Text>
    </Flex>
  );
}
