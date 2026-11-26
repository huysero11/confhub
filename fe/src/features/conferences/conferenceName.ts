// conferenceName.ts — chọn tên hội nghị theo ngôn ngữ đang chọn (BR17: luôn có đủ 2 bản).
import { toAppLanguage } from "@/i18n/i18n";

type ConferenceNames = {
  nameVi: string;
  nameEn: string;
};

export function getConferenceName(conference: ConferenceNames, language: string): string {
  return toAppLanguage(language) === "en" ? conference.nameEn : conference.nameVi;
}
