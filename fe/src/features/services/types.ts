// types.ts — kiểu dữ liệu gửi / nhận của API dịch vụ phía ban tổ chức: danh mục (UC21), suất trong khung nghỉ
// và yêu cầu thiết bị (UC24).

// ---------- DANH MỤC ----------

// Consumable: hàng tiêu hao, đếm theo người. Rental: hàng cho thuê, đếm theo phòng đang có phiên.
export type ServiceItemKind = "Consumable" | "Rental";

export type ServiceItem = {
  id: string;
  nameVi: string;
  nameEn: string;
  kind: ServiceItemKind;
  unitPrice: number;
  // Hai số chỉ có ở hàng cho thuê.
  quantityPerRoom: number | null;
  availableQuantity: number | null;
  supplierId: string;
  supplierName: string;
};

export type Supplier = {
  id: string;
  fullName: string;
  organization: string | null;
  email: string;
};

// Loại chỉ gửi lúc thêm: sau đó không đổi được (BR91).
export type UpdateServiceItemRequest = {
  nameVi: string;
  nameEn: string;
  unitPrice: number;
  quantityPerRoom: number | null;
  availableQuantity: number | null;
  supplierId: string;
};

export type CreateServiceItemRequest = UpdateServiceItemRequest & {
  kind: ServiceItemKind;
};

// ---------- SUẤT TRONG KHUNG NGHỈ ----------

export type BreakServiceRequest = {
  serviceItemId: string;
  // true: người tham dự tự chọn; false: gồm trong vé.
  isServiceOptional: boolean;
};

// ---------- YÊU CẦU THIẾT BỊ ----------

export type EquipmentRequestStatus = "Pending" | "Approved" | "Rejected";

export type EquipmentRequest = {
  id: string;
  sessionId: string;
  sessionTitleVi: string;
  sessionTitleEn: string;
  speakerNames: string[];
  serviceItemId: string;
  serviceItemNameVi: string;
  serviceItemNameEn: string;
  quantity: number;
  status: EquipmentRequestStatus;
};

export type AddEquipmentRequest = {
  sessionId: string;
  serviceItemId: string;
  quantity: number;
};

export type ReviewEquipmentRequest = {
  isApproved: boolean;
  quantity: number;
};
