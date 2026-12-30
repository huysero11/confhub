// serviceFixtures.ts — dữ liệu mẫu cho test dịch vụ (T6.2): danh mục, nhà cung cấp, yêu cầu thiết bị, thiết bị của
// một phiên phía diễn giả.
import type { SessionResponse } from "@/lib/authSession";
import type { ConferenceDetail } from "@/features/conferences/types";
import type { EquipmentRequest, ServiceItem, Supplier } from "@/features/services/types";
import type { SessionEquipment } from "@/features/speaking/types";
import { conferenceDetail, organizerSession } from "./conferenceFixtures";

export const serviceOrganizerSession: SessionResponse = {
  ...organizerSession,
  user: {
    ...organizerSession.user,
    permissions: [...organizerSession.user.permissions, "Service.Manage"],
  },
};

export const suppliers: Supplier[] = [
  {
    id: "supplier-1",
    fullName: "Lê Cung",
    organization: "ConfHub Catering",
    email: "supplier@example.com",
  },
];

export const serviceItems: ServiceItem[] = [
  {
    id: "item-lunch",
    nameVi: "Cơm trưa",
    nameEn: "Lunch",
    kind: "Consumable",
    unitPrice: 80000,
    quantityPerRoom: null,
    availableQuantity: null,
    supplierId: "supplier-1",
    supplierName: "ConfHub Catering",
  },
  {
    id: "item-micro",
    nameVi: "Micro",
    nameEn: "Microphone",
    kind: "Rental",
    unitPrice: 100000,
    quantityPerRoom: 2,
    availableQuantity: 4,
    supplierId: "supplier-1",
    supplierName: "ConfHub Catering",
  },
];

// Ngày 1: Nghỉ trưa đang phục vụ cơm trưa, gồm trong vé, 120 voucher. Ngày 2 chưa phục vụ gì.
export const servedConference: ConferenceDetail = {
  ...conferenceDetail,
  days: conferenceDetail.days.map((day) =>
    day.id === "day-1"
      ? {
          ...day,
          breaks: [
            {
              ...day.breaks[0],
              serviceItemId: "item-lunch",
              isServiceOptional: false,
              voucherCount: 120,
            },
          ],
        }
      : day,
  ),
};

export const equipmentRequests: EquipmentRequest[] = [
  {
    id: "request-1",
    sessionId: "session-1",
    sessionTitleVi: "AI trong nông nghiệp",
    sessionTitleEn: "AI in agriculture",
    speakerNames: ["Trần Long"],
    serviceItemId: "item-micro",
    serviceItemNameVi: "Micro",
    serviceItemNameEn: "Microphone",
    quantity: 2,
    status: "Pending",
  },
  {
    id: "request-2",
    sessionId: "session-2",
    sessionTitleVi: "Kinh tế tuần hoàn",
    sessionTitleEn: "Circular economy",
    speakerNames: ["Phạm Bình"],
    serviceItemId: "item-micro",
    serviceItemNameVi: "Micro",
    serviceItemNameEn: "Microphone",
    quantity: 1,
    status: "Approved",
  },
];

export const sessionEquipment: SessionEquipment = {
  canEdit: true,
  items: [
    { id: "item-micro", nameVi: "Micro", nameEn: "Microphone", quantityPerRoom: 2 },
    { id: "item-board", nameVi: "Bảng viết", nameEn: "Whiteboard", quantityPerRoom: 0 },
  ],
  requests: [{ id: "request-1", serviceItemId: "item-micro", quantity: 1, status: "Pending" }],
};
