// types.ts — kiểu dữ liệu gửi / nhận của API loại vé (UC09).
// Giá là số nguyên đồng (VND).

export type TicketType = {
  id: string;
  nameVi: string;
  nameEn: string;
  price: number;
  quota: number;
  // Số chỗ đang giữ = đăng ký đã duyệt + chờ duyệt (BR50).
  heldCount: number;
  // Số đăng ký mọi trạng thái — > 0 thì không đổi giá, không xóa được (BR44).
  registrationCount: number;
  waitlistCount: number;
};

export type TicketTypeRequest = {
  nameVi: string;
  nameEn: string;
  price: number;
  quota: number;
};

export type TicketTypeUpdateResponse = {
  // Số người trong danh sách chờ vừa được xếp chỗ vì số vé tăng (BR51).
  promotedCount: number;
};
