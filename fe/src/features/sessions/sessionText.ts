// sessionText.ts — chọn tên track / tiêu đề phiên theo ngôn ngữ đang chọn (BR17: luôn đủ 2 bản).
import { toAppLanguage } from "@/i18n/i18n";

type TrackNames = {
  nameVi: string;
  nameEn: string;
};

type SessionTitles = {
  titleVi: string;
  titleEn: string;
};

export function getTrackName(track: TrackNames, language: string): string {
  return toAppLanguage(language) === "en" ? track.nameEn : track.nameVi;
}

export function getSessionTitle(session: SessionTitles, language: string): string {
  return toAppLanguage(language) === "en" ? session.titleEn : session.titleVi;
}
