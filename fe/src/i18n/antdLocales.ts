// antdLocales.ts — ánh xạ ngôn ngữ của ứng dụng sang gói chữ có sẵn của antd.
// Chứa: bảng "vi" | "en" → locale của antd (chữ trong lịch, phân trang, "Không có dữ liệu"...).
// Import bản ES module (antd/es/...): bản "antd/locale/..." là CommonJS, Vite dev trả về dạng
// { default: ... } nên antd không đọc được và lịch vẫn hiện tiếng Anh.
import type { Locale } from "antd/es/locale";
import enUS from "antd/es/locale/en_US";
import viVN from "antd/es/locale/vi_VN";
import type { AppLanguage } from "@/i18n/i18n";

export const antdLocales: Record<AppLanguage, Locale> = {
  vi: viVN,
  en: enUS,
};
