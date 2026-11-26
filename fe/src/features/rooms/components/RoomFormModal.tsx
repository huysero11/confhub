// RoomFormModal.tsx — hộp thêm / sửa phòng: tên + sức chứa (BR27).
// Có room → sửa phòng đó; không có → thêm mới. Trùng tên (409 RoomNameTaken) báo dưới ô tên.
// Trang chỉ vẽ hộp khi đang mở, đóng là gỡ hẳn → mỗi lần mở là form và lỗi mới.
import { Alert, App, Form, Input, InputNumber, Modal } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useFormErrors, type FormErrorOptions } from "@/features/auth/hooks/useFormErrors";
import { useAddRoom, useUpdateRoom } from "../hooks/useRoomMutations";
import type { Room, RoomRequest } from "../types";

const roomErrorOptions: FormErrorOptions = {
  codeFields: { RoomNameTaken: "name" },
};

const MIN_CAPACITY = 1;
const MAX_CAPACITY = 10000;

type RoomFormModalProps = {
  conferenceId: string;
  room?: Room;
  onClose: () => void;
};

export function RoomFormModal({ conferenceId, room, onClose }: RoomFormModalProps) {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const [form] = Form.useForm<RoomRequest>();
  const addRoom = useAddRoom(conferenceId);
  const updateRoom = useUpdateRoom(conferenceId);

  // Thêm hay sửa dùng chung form, chỉ khác mutation
  const mutation = room ? updateRoom : addRoom;
  const alertError = useFormErrors(form, mutation.error, roomErrorOptions);
  const title = room ? t("rooms.editTitle") : t("rooms.addTitle");

  function submit(fields: RoomRequest) {
    if (mutation.isPending) {
      return;
    }

    const request = { name: fields.name.trim(), capacity: fields.capacity };

    function finish() {
      void message.success(t("rooms.saved"));
      onClose();
    }

    if (room) {
      updateRoom.mutate({ roomId: room.id, request }, { onSuccess: finish });
    } else {
      addRoom.mutate(request, { onSuccess: finish });
    }
  }

  return (
    <Modal
      open
      title={title}
      okText={t("common.save")}
      cancelText={t("common.cancel")}
      confirmLoading={mutation.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      // Bấm ra ngoài hộp không đóng, tránh mất dữ liệu đang nhập
      maskClosable={false}
    >
      <Form
        form={form}
        aria-label={title}
        layout="vertical"
        initialValues={room ? { name: room.name, capacity: room.capacity } : {}}
        onFinish={submit}
        disabled={mutation.isPending}
      >
        {/* Lỗi không gắn được vào ô nào */}
        {alertError && (
          <Form.Item>
            <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />
          </Form.Item>
        )}

        {/* Tên phòng (không trùng trong hội nghị, không phân biệt hoa thường) */}
        <Form.Item
          name="name"
          label={t("rooms.fields.name")}
          rules={[
            { required: true, whitespace: true, message: t("validation.NotEmptyValidator") },
            {
              max: 50,
              transform: (name: string | undefined) => name?.trim(),
              message: t("validation.maxLength", { max: 50 }),
            },
          ]}
        >
          <Input placeholder={t("rooms.placeholders.name")} />
        </Form.Item>

        {/* Sức chứa */}
        <Form.Item
          name="capacity"
          label={t("rooms.fields.capacity")}
          extra={t("rooms.capacityHint")}
          rules={[
            { required: true, message: t("validation.NotEmptyValidator") },
            {
              type: "integer",
              min: MIN_CAPACITY,
              max: MAX_CAPACITY,
              message: t("validation.CapacityRange"),
            },
          ]}
        >
          <InputNumber precision={0} suffix={t("rooms.seats")} style={{ width: "100%" }} />
        </Form.Item>

        {/* Nút gửi ẩn: nhấn Enter trong ô là lưu (nút Lưu thật nằm ở chân hộp, ngoài form) */}
        <button type="submit" hidden />
      </Form>
    </Modal>
  );
}
