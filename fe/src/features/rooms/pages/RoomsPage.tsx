// RoomsPage.tsx — trang Phòng (/manage/conferences/:conferenceId/rooms, cần Room.Manage).
// 3 số liệu (số phòng, tổng chỗ, phòng lớn nhất), bảng phòng theo sức chứa giảm dần,
// thêm / sửa trong hộp RoomFormModal, xóa hỏi xác nhận.
import { useState } from "react";
import { App, Button, Col, Popconfirm, Row, Space, Table, Typography, theme } from "antd";
import { PlusOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { PageHeader } from "@/components/PageHeader";
import { StatCard } from "@/components/StatCard";
import { ConferenceQueryFallback } from "@/features/conferences/components/ConferenceQueryFallback";
import { useConferenceIdParam } from "@/features/conferences/hooks/useConferenceIdParam";
import { getErrorMessage } from "@/i18n/errorMessage";
import { RoomFormModal } from "../components/RoomFormModal";
import { useDeleteRoom } from "../hooks/useRoomMutations";
import { useRooms } from "../hooks/useRooms";
import type { Room } from "../types";

// Hộp đang mở: thêm phòng (room rỗng) hoặc sửa một phòng.
type RoomModalState = { room?: Room };

export function RoomsPage() {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const { message } = App.useApp();
  const conferenceId = useConferenceIdParam();
  const roomsQuery = useRooms(conferenceId);
  const deleteRoom = useDeleteRoom(conferenceId);
  const [roomModal, setRoomModal] = useState<RoomModalState | null>(null);
  const rooms = roomsQuery.data;

  if (!rooms) {
    return (
      <ConferenceQueryFallback error={roomsQuery.error} onRetry={() => void roomsQuery.refetch()} />
    );
  }

  // ---------- SỐ LIỆU ----------

  // Backend trả theo sức chứa giảm dần → phòng đầu tiên là phòng lớn nhất.
  let seatCount = 0;
  for (const room of rooms) {
    seatCount += room.capacity;
  }
  const largestRoom = rooms.length > 0 ? rooms[0] : null;

  // ---------- XÓA ----------

  async function removeRoom(room: Room) {
    try {
      await deleteRoom.mutateAsync(room.id);
      void message.success(t("rooms.deleted"));
    } catch (failure) {
      void message.error(getErrorMessage(t, failure));
    }
  }

  return (
    <>
      <PageHeader
        title={t("rooms.title")}
        extra={
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setRoomModal({})}>
            {t("rooms.add")}
          </Button>
        }
      />

      {/* Số liệu */}
      <Row gutter={[token.marginMD, token.marginMD]} style={{ marginBottom: token.marginLG }}>
        <Col xs={24} sm={8}>
          <StatCard value={rooms.length} label={t("rooms.count")} />
        </Col>
        <Col xs={24} sm={8}>
          <StatCard value={seatCount} label={t("rooms.totalSeats")} />
        </Col>
        <Col xs={24} sm={8}>
          <StatCard
            value={largestRoom ? largestRoom.capacity : "–"}
            label={
              largestRoom ? t("rooms.largestNamed", { name: largestRoom.name }) : t("rooms.largest")
            }
          />
        </Col>
      </Row>

      {/* Bảng phòng */}
      <Table<Room>
        rowKey="id"
        dataSource={rooms}
        pagination={false}
        locale={{ emptyText: t("rooms.empty") }}
        columns={[
          { key: "name", title: t("rooms.fields.name"), dataIndex: "name" },
          {
            key: "capacity",
            title: t("rooms.fields.capacity"),
            dataIndex: "capacity",
            align: "right",
          },
          {
            key: "actions",
            title: t("common.actions"),
            align: "right",
            render: (_, room) => (
              <Space size="small">
                <Button type="link" onClick={() => setRoomModal({ room })}>
                  {t("common.edit")}
                </Button>
                <Popconfirm
                  title={t("rooms.deleteTitle", { name: room.name })}
                  description={
                    room.publishedSessionCount > 0
                      ? t("rooms.deleteScheduled", { count: room.publishedSessionCount })
                      : undefined
                  }
                  okText={t("common.delete")}
                  cancelText={t("common.cancel")}
                  okButtonProps={{ danger: true }}
                  onConfirm={() => removeRoom(room)}
                >
                  <Button type="link" danger>
                    {t("common.delete")}
                  </Button>
                </Popconfirm>
              </Space>
            ),
          },
        ]}
      />

      {/* Ghi chú thiết bị (G6) */}
      <Typography.Paragraph type="secondary" style={{ marginTop: token.marginMD }}>
        {t("rooms.equipmentNote")}
      </Typography.Paragraph>

      {/* Hộp thêm / sửa phòng */}
      {roomModal && (
        <RoomFormModal
          conferenceId={conferenceId}
          room={roomModal.room}
          onClose={() => setRoomModal(null)}
        />
      )}
    </>
  );
}
