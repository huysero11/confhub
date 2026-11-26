// formValues.ts — đổi giá trị form thông tin hội nghị ↔ dữ liệu API (dùng chung Tạo và Tổng quan).
// Cắt khoảng trắng 2 đầu; mô tả bỏ trống gửi null; hạn đăng ký đổi theo giờ nơi tổ chức.
import type { Dayjs } from "@/lib/dayjs";
import type { ConferenceDetail, ConferenceDetailsRequest } from "./types";
import { fromVenueIso, toVenueIso } from "./venueTime";

export type ConferenceDetailsFields = {
  nameVi: string;
  nameEn: string;
  descriptionVi?: string;
  descriptionEn?: string;
  venue: string;
  registrationCloseAt: Dayjs;
  requireApproval: boolean;
};

export function toDetailsRequest(fields: ConferenceDetailsFields): ConferenceDetailsRequest {
  return {
    nameVi: fields.nameVi.trim(),
    nameEn: fields.nameEn.trim(),
    descriptionVi: toOptionalText(fields.descriptionVi),
    descriptionEn: toOptionalText(fields.descriptionEn),
    venue: fields.venue.trim(),
    registrationCloseAt: toVenueIso(fields.registrationCloseAt),
    requireApproval: fields.requireApproval,
  };
}

export function toDetailsFields(conference: ConferenceDetail): ConferenceDetailsFields {
  return {
    nameVi: conference.nameVi,
    nameEn: conference.nameEn,
    descriptionVi: conference.descriptionVi ?? undefined,
    descriptionEn: conference.descriptionEn ?? undefined,
    venue: conference.venue,
    registrationCloseAt: fromVenueIso(conference.registrationCloseAt),
    requireApproval: conference.requireApproval,
  };
}

// Helper của toDetailsRequest (cùng file): chuỗi rỗng / toàn khoảng trắng → null.
function toOptionalText(text: string | undefined): string | null {
  const trimmedText = text?.trim();

  return trimmedText ? trimmedText : null;
}
