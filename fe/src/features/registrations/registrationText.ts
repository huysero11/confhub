// registrationText.ts — chữ hiển thị cho chế độ ăn, dị ứng, thời điểm đăng ký.
import type { TFunction } from "i18next";
import { fromVenueIso } from "@/features/conferences/venueTime";
import type { MealSummary } from "./types";

// ["Seafood", "Peanut"] → "Hải sản · Đậu phộng".
export function getAllergyText(t: TFunction, allergies: string[]) {
  const names = [];
  for (const allergy of allergies) {
    names.push(t(`registrations.allergies.${allergy}`));
  }

  return names.join(" · ");
}

// Chỉ liệt kê dị ứng có người: "Hải sản 12 · Đậu phộng 5"; không ai dị ứng → chuỗi rỗng.
export function getMealAllergyText(t: TFunction, meals: MealSummary) {
  const counts: [string, number][] = [
    ["Seafood", meals.seafood],
    ["Peanut", meals.peanut],
    ["Dairy", meals.dairy],
    ["Gluten", meals.gluten],
  ];

  const parts = [];
  for (const [allergy, count] of counts) {
    if (count > 0) {
      parts.push(`${t(`registrations.allergies.${allergy}`)} ${count}`);
    }
  }

  return parts.join(" · ");
}

// Thời điểm đăng ký theo giờ nơi tổ chức: "09:41 30/11".
export function formatRegisteredAt(createdAt: string) {
  return fromVenueIso(createdAt).format("HH:mm DD/MM");
}
