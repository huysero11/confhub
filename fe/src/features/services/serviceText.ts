// serviceText.ts — chữ hiển thị của mặt hàng: tên theo ngôn ngữ đang chọn, số tiền trả nhà cung cấp.
import { toAppLanguage } from "@/i18n/i18n";

type ItemNames = {
  nameVi: string;
  nameEn: string;
};

export function getItemName(item: ItemNames, language: string): string {
  return toAppLanguage(language) === "en" ? item.nameEn : item.nameVi;
}

// Khác formatPrice của vé: đây là tiền ban tổ chức trả, giá 0 vẫn hiện "0 ₫" chứ không phải "Miễn phí".
export function formatMoney(amount: number, language: string): string {
  const locale = toAppLanguage(language) === "en" ? "en-US" : "vi-VN";

  return new Intl.NumberFormat(locale, {
    style: "currency",
    currency: "VND",
    maximumFractionDigits: 0,
  }).format(amount);
}
