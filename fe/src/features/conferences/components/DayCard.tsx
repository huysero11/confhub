// DayCard.tsx — thẻ một ngày tổ chức: tiêu đề "Ngày N · thứ ngày", giờ, Sửa / Xóa ngày,
// thanh thời gian, danh sách khung nghỉ (Sửa / Xóa) và nút thêm khung nghỉ.
// Chỉ hiển thị và báo thao tác lên trang (ConferenceDaysPage giữ modal, gọi API).
import { Button, Card, Flex, List, Popconfirm, Space, Tooltip, Typography } from "antd";
import { PlusOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { formatDate, formatWeekday } from "../dateText";
import type { BreakSlot, ConferenceDay } from "../types";
import { DayTimeline } from "./DayTimeline";

type DayCardProps = {
  day: ConferenceDay;
  dayNumber: number;
  // Còn 1 ngày thì không xóa được (BR21).
  canDelete: boolean;
  onEditDay: () => void;
  onDeleteDay: () => void;
  onAddBreak: () => void;
  onEditBreak: (breakSlot: BreakSlot) => void;
  onDeleteBreak: (breakSlot: BreakSlot) => Promise<void>;
};

export function DayCard({
  day,
  dayNumber,
  canDelete,
  onEditDay,
  onDeleteDay,
  onAddBreak,
  onEditBreak,
  onDeleteBreak,
}: DayCardProps) {
  const { t, i18n } = useTranslation();
  const dayTitle = t("days.dayTitle", {
    number: dayNumber,
    weekday: formatWeekday(day.date, i18n.language),
    date: formatDate(day.date, i18n.language),
  });

  // Nút xóa ngày: tắt kèm giải thích khi đây là ngày cuối cùng
  const deleteDayButton = (
    <Button type="link" danger disabled={!canDelete} onClick={onDeleteDay}>
      {t("common.delete")}
    </Button>
  );

  return (
    <Card>
      {/* Tiêu đề ngày, giờ, Sửa / Xóa ngày (màn hẹp thì phần giờ và nút xuống dòng) */}
      <Flex justify="space-between" align="center" gap="small" wrap>
        <Typography.Title level={5} style={{ margin: 0 }}>
          {dayTitle}
        </Typography.Title>
        <Space size="small" wrap>
          <Typography.Text strong>
            {day.startTime} – {day.endTime}
          </Typography.Text>
          <Button
            type="link"
            onClick={onEditDay}
            aria-label={t("days.editDayNamed", { name: dayTitle })}
          >
            {t("common.edit")}
          </Button>
          {canDelete ? (
            deleteDayButton
          ) : (
            <Tooltip title={t("errors.LastDayRequired")}>{deleteDayButton}</Tooltip>
          )}
        </Space>
      </Flex>

      {/* Thanh thời gian */}
      <DayTimeline day={day} />

      {/* Khung nghỉ (backend đã sắp theo giờ bắt đầu) */}
      <List
        dataSource={day.breaks}
        locale={{ emptyText: t("days.noBreaks") }}
        renderItem={(breakSlot) => (
          <List.Item
            actions={[
              <Button key="edit" type="link" onClick={() => onEditBreak(breakSlot)}>
                {t("common.edit")}
              </Button>,
              <Popconfirm
                key="delete"
                title={t("days.deleteBreakTitle", { name: breakSlot.name })}
                description={
                  breakSlot.voucherCount > 0
                    ? t("days.deleteBreakVouchers", { count: breakSlot.voucherCount })
                    : undefined
                }
                okText={t("common.delete")}
                cancelText={t("common.cancel")}
                okButtonProps={{ danger: true }}
                onConfirm={() => onDeleteBreak(breakSlot)}
              >
                <Button type="link" danger>
                  {t("common.delete")}
                </Button>
              </Popconfirm>,
            ]}
          >
            <Flex gap="middle" wrap>
              <Typography.Text strong>
                {breakSlot.startTime} – {breakSlot.endTime}
              </Typography.Text>
              <Typography.Text>{breakSlot.name}</Typography.Text>
            </Flex>
          </List.Item>
        )}
      />

      {/* Thêm khung nghỉ */}
      <Button type="dashed" icon={<PlusOutlined />} onClick={onAddBreak}>
        {t("days.addBreak")}
      </Button>
    </Card>
  );
}
