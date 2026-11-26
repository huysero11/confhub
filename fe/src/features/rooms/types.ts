// types.ts — kiểu dữ liệu gửi / nhận của API phòng (UC04).
export type Room = {
  id: string;
  name: string;
  capacity: number;
};

export type RoomRequest = {
  name: string;
  capacity: number;
};
