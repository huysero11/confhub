// priceText.ts — hiện giá vé theo ngôn ngữ: "300.000 ₫" / "₫300,000"; giá 0 → "Miễn phí" / "Free".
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
