// priceText.ts — hiện giá vé theo ngôn ngữ: "300.000 ₫" / "₫300,000"; giá 0 → "Miễn phí" / "Free";
// đổi số ↔ chữ cho ô nhập giá.
import type { TFunction } from "i18next";

export function formatPrice(t: TFunction, language: string, price: number) {
  if (price === 0) {
    return t("ticketTypes.free");
  }

  const locale = language === "en" ? "en-US" : "vi-VN";

  return new Intl.NumberFormat(locale, {
    style: "currency",
    currency: "VND",
    maximumFractionDigits: 0,
  }).format(price);
}

// Ô giá hiện dấu chấm ngăn nghìn (300.000), lưu số nguyên.
export function formatThousands(value: number | string | undefined) {
  if (value === undefined || value === "") {
    return "";
  }

  return String(value).replace(/\B(?=(\d{3})+(?!\d))/g, ".");
}

export function parseThousands(text: string | undefined) {
  return Number((text ?? "").replace(/\D/g, ""));
}
