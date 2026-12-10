// types.ts — kiểu dữ liệu gửi / nhận của API phòng (UC04).
export type Room = {
  id: string;
  name: string;
  capacity: number;
  // Số phiên của lịch đang công bố đặt ở phòng này — hộp xác nhận xóa nêu ra (BR78).
  publishedSessionCount: number;
};

export type RoomRequest = {
  name: string;
  capacity: number;
};
