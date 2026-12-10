// scheduleText.ts — chữ hiển thị của trang Lịch: tên phiên, ngày, vị trí, vi phạm, lý do chưa xếp, số liệu.
import type { TFunction } from "i18next";
import { formatWeekday } from "@/features/conferences/dateText";
import { parseApiDate } from "@/features/conferences/venueTime";
import { toAppLanguage } from "@/i18n/i18n";
import type {
  ScheduleDay,
  ScheduleItem,
  SchedulePlacement,
  ScheduleRoom,
  ScheduleVersionDetail,
  ScheduleVersionListItem,
  ScheduleVersionStatus,
} from "./types";

// Màu Tag trạng thái bản lịch (có sẵn của antd).
export const versionStatusColors: Record<ScheduleVersionStatus, string> = {
  Running: "processing",
  Draft: "default",
  Published: "success",
  Superseded: "default",
  Failed: "error",
};

// ---------- TÊN, NGÀY, VỊ TRÍ ----------

export function getSessionTitle(item: { titleVi: string; titleEn: string }, language: string) {
  return toAppLanguage(language) === "en" ? item.titleEn : item.titleVi;
}

// "Thứ Năm 03/12" (vi) hoặc "Thursday 12/03" (en).
export function getDayLabel(day: ScheduleDay, language: string): string {
  const date = parseApiDate(day.date);
  const shortDate = toAppLanguage(language) === "en" ? date.format("MM/DD") : date.format("DD/MM");

  return `${formatWeekday(day.date, language)} ${shortDate}`;
}

// "Thứ Năm 03/12 09:00–10:00 · P101".
export function formatPlacement(
  placement: SchedulePlacement,
  days: ScheduleDay[],
  rooms: ScheduleRoom[],
  language: string,
): string {
  let dayLabel = "";
  for (const day of days) {
    if (day.id === placement.dayId) {
      dayLabel = getDayLabel(day, language);
    }
  }

  let roomName = "";
  for (const room of rooms) {
    if (room.id === placement.roomId) {
      roomName = room.name;
    }
  }

  return `${dayLabel} ${placement.startTime}–${placement.endTime} · ${roomName}`;
}

// "Bản 3 · Nháp · M4 — luyện kim".
export function getVersionLabel(
  t: TFunction,
  version: Pick<ScheduleVersionListItem, "number" | "status" | "method">,
): string {
  return [
    t("schedule.versionNumber", { number: version.number }),
    t(`schedule.status.${version.status}`),
    t(`schedule.methods.${version.method}`),
  ].join(" · ");
}

// ---------- VI PHẠM ----------

// Vi phạm của một phiên kèm phiên liên quan: "Trùng phòng với «Tài chính xanh»".
export function getViolationTexts(
  t: TFunction,
  detail: ScheduleVersionDetail,
  sessionId: string,
  language: string,
): string[] {
  const titles = new Map<string, string>();
  for (const item of detail.items) {
    titles.set(item.sessionId, getSessionTitle(item, language));
  }

  const texts: string[] = [];
  for (const violation of detail.violations) {
    if (!violation.sessionIds.includes(sessionId)) {
      continue;
    }

    const otherTitles: string[] = [];
    for (const otherId of violation.sessionIds) {
      if (otherId !== sessionId) {
        otherTitles.push(`«${titles.get(otherId) ?? ""}»`);
      }
    }

    const codeText = t(`schedule.codes.${violation.code}`);
    texts.push(
      otherTitles.length > 0
        ? t("schedule.violationWith", { code: codeText, sessions: otherTitles.join(", ") })
        : codeText,
    );
  }

  return texts;
}

// Phiên nào đang dính vi phạm (viền đỏ trên lưới).
export function getViolatingSessionIds(detail: ScheduleVersionDetail): Set<string> {
  const sessionIds = new Set<string>();
  for (const violation of detail.violations) {
    for (const sessionId of violation.sessionIds) {
      sessionIds.add(sessionId);
    }
  }

  return sessionIds;
}

// "1 vi phạm và 2 phiên chưa có giờ" — chỉ nêu phần khác 0 (bản đang công bố sau khi dữ liệu đổi — BR78).
export function getPublishedProblemsText(
  t: TFunction,
  violationCount: number,
  unplacedCount: number,
): string {
  const parts: string[] = [];
  if (violationCount > 0) {
    parts.push(t("schedule.problems.violations", { count: violationCount }));
  }
  if (unplacedCount > 0) {
    parts.push(t("schedule.problems.unplaced", { count: unplacedCount }));
  }

  return parts.join(t("schedule.problems.separator"));
}

// ---------- LÝ DO CHƯA XẾP (BR67) ----------

// Lý do chính = mã chặn nhiều mốc nhất; phiên mới / BTC tự bỏ ra có chữ riêng.
export function getUnplacedReasonText(t: TFunction, item: ScheduleItem): string {
  if (item.isNew) {
    return t("schedule.unplacedReasons.new");
  }

  if (!item.unplacedReason) {
    return t("schedule.unplacedReasons.manual");
  }

  let mainCode = "";
  let mainCount = -1;
  for (const [code, count] of Object.entries(item.unplacedReason)) {
    if (count > mainCount) {
      mainCode = code;
      mainCount = count;
    }
  }

  if (mainCode === "RoomRemoved" || mainCode === "DayRemoved") {
    return t(`schedule.unplacedReasons.${mainCode}`);
  }

  const details: string[] = [];
  for (const [code, count] of Object.entries(item.unplacedReason)) {
    details.push(t("schedule.unplacedReasons.slotCount", { code, count }));
  }

  return t("schedule.unplacedReasons.main", {
    reason: t(`schedule.unplacedReasons.${mainCode}`, { defaultValue: mainCode }),
    details: details.join(", "),
  });
}

// ---------- SỐ LIỆU ----------

// 0,92 → "92 %" (vi) / "92%" (en).
export function formatPercent(rate: number, language: string): string {
  return new Intl.NumberFormat(toAppLanguage(language), {
    style: "percent",
    maximumFractionDigits: 0,
  }).format(rate);
}

// 1800 → "1,8 s"; dưới 1 giây ghi ms.
export function formatDuration(durationMs: number, language: string): string {
  if (durationMs < 1000) {
    return `${durationMs} ms`;
  }

  const seconds = new Intl.NumberFormat(toAppLanguage(language), {
    maximumFractionDigits: 1,
  }).format(durationMs / 1000);

  return `${seconds} s`;
}

// Số lẻ ở bảng các bản (B, f): 2 chữ số sau dấu phẩy.
export function formatDecimal(value: number | null, language: string): string {
  if (value === null) {
    return "—";
  }

  return new Intl.NumberFormat(toAppLanguage(language), { maximumFractionDigits: 2 }).format(value);
}
