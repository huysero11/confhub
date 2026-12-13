// ProgramByDay.tsx — chương trình đã công bố xem theo ngày (BR77): mỗi ngày một thẻ, mỗi giờ bắt đầu một dòng (giờ
// bên trái, các phiên cùng giờ cạnh nhau — màn hẹp tự xuống dòng), khung nghỉ là dòng xám; cuối cùng nhóm phiên
// "Đang cập nhật giờ". Thẻ phiên do ProgramList vẽ (renderSession) để dùng chung cách hiện sao, trùng giờ.
import type { ReactNode } from "react";
import { Card, Flex, Typography, theme } from "antd";
import { useTranslation } from "react-i18next";
import { formatWeekdayShort } from "@/features/conferences/dateText";
import { formatTimeRange, getDayRows } from "../programTimes";
import type { ProgramDay, ProgramSession } from "../types";

type ProgramByDayProps = {
  days: ProgramDay[];
  sessions: ProgramSession[];
  renderSession: (session: ProgramSession) => ReactNode;
};

export function ProgramByDay({ days, sessions, renderSession }: ProgramByDayProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const unscheduledSessions = sessions.filter((session) => session.placement === null);

  return (
    <Flex vertical gap="middle">
      {days.map((day) => {
        const rows = getDayRows(day, sessions);
        if (rows.length === 0) {
          return null;
        }

        return (
          <Card
            key={day.id}
            size="small"
            title={formatWeekdayShort(day.date, i18n.language)}
            extra={
              <Typography.Text type="secondary">
                {formatTimeRange(day.startTime, day.endTime)}
              </Typography.Text>
            }
            styles={{ body: { padding: 0 } }}
          >
            {rows.map((row, index) => {
              const rowStyle = {
                padding: `${token.paddingSM}px ${token.padding}px`,
                borderTop:
                  index === 0 ? undefined : `${token.lineWidth}px solid ${token.colorSplit}`,
              };

              // Khung nghỉ: dòng xám "12:00–13:00  Nghỉ trưa"
              if (row.kind === "break") {
                return (
                  <Flex
                    key={`break-${row.breakSlot.id}`}
                    gap="middle"
                    style={{ ...rowStyle, background: token.colorFillQuaternary }}
                  >
                    <Typography.Text type="secondary" style={{ width: 96, flexShrink: 0 }}>
                      {formatTimeRange(row.breakSlot.startTime, row.breakSlot.endTime)}
                    </Typography.Text>
                    <Typography.Text type="secondary">{row.breakSlot.name}</Typography.Text>
                  </Flex>
                );
              }

              // Giờ bắt đầu + các phiên cùng giờ
              return (
                <Flex key={`slot-${row.startTime}`} gap="middle" wrap style={rowStyle}>
                  <Typography.Text strong style={{ width: 96, flexShrink: 0, paddingTop: 6 }}>
                    {row.startTime.slice(0, 5)}
                  </Typography.Text>
                  <div
                    style={{
                      flex: 1,
                      minWidth: 220,
                      display: "grid",
                      gridTemplateColumns: "repeat(auto-fit, minmax(220px, 1fr))",
                      gap: token.marginXS,
                    }}
                  >
                    {row.sessions.map((session) => (
                      <div key={session.id}>{renderSession(session)}</div>
                    ))}
                  </div>
                </Flex>
              );
            })}
          </Card>
        );
      })}

      {/* Phiên bản công bố chưa xếp (thêm sau khi công bố, mất phòng — BR78) */}
      {unscheduledSessions.length > 0 && (
        <Card size="small" title={t("browse.unscheduledGroup")}>
          <Flex vertical gap="small">
            {unscheduledSessions.map((session) => (
              <div key={session.id}>{renderSession(session)}</div>
            ))}
          </Flex>
        </Card>
      )}
    </Flex>
  );
}
