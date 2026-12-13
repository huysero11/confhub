// programTimes.ts — giờ trong chương trình đã công bố: trùng giờ với phiên đã chọn (BR84), các dòng của một ngày
// (theo giờ bắt đầu, khung nghỉ xen giữa), chữ "Thứ Năm 03/12 · 09:00–10:00 · P101".
import { formatWeekdayShort } from "@/features/conferences/dateText";
import type { BreakSlot } from "@/features/conferences/types";
import { toMinutes } from "@/features/conferences/venueTime";
import type { Program, ProgramDay, ProgramPlacement, ProgramSession } from "./types";

// ---------- TRÙNG GIỜ ----------

// Cùng ngày và khoảng giờ giao nhau; chạm đầu mút (10:00 kết thúc, 10:00 bắt đầu) không tính.
export function isOverlapping(first: ProgramPlacement, second: ProgramPlacement): boolean {
  return (
    first.dayId === second.dayId &&
    toMinutes(first.startTime) < toMinutes(second.endTime) &&
    toMinutes(second.startTime) < toMinutes(first.endTime)
  );
}

// Phiên trùng giờ với ít nhất một phiên đã chọn (khác chính nó) → nhãn vàng "Trùng giờ với phiên bạn chọn".
export function getConflictingSessionIds(program: Program, interestIds: string[]): Set<string> {
  const interestedSessions: ProgramSession[] = [];
  for (const session of program.sessions) {
    if (interestIds.includes(session.id)) {
      interestedSessions.push(session);
    }
  }

  const conflictingIds = new Set<string>();
  for (const session of program.sessions) {
    if (!session.placement) {
      continue;
    }

    for (const interested of interestedSessions) {
      if (
        interested.id !== session.id &&
        interested.placement &&
        isOverlapping(session.placement, interested.placement)
      ) {
        conflictingIds.add(session.id);
      }
    }
  }

  return conflictingIds;
}

// ---------- DÒNG CỦA MỘT NGÀY ----------

export type ProgramDayRow =
  | { kind: "sessions"; startTime: string; sessions: ProgramSession[] }
  | { kind: "break"; startTime: string; breakSlot: BreakSlot };

// Mỗi giờ bắt đầu một dòng (các phiên cùng giờ sắp theo phòng), khung nghỉ xen vào theo giờ.
export function getDayRows(day: ProgramDay, sessions: ProgramSession[]): ProgramDayRow[] {
  const rows: ProgramDayRow[] = [];
  for (const session of sessions) {
    if (!session.placement || session.placement.dayId !== day.id) {
      continue;
    }

    const startTime = session.placement.startTime;
    const row = rows.find((candidate) => candidate.startTime === startTime);
    if (row && row.kind === "sessions") {
      row.sessions.push(session);
    } else {
      rows.push({ kind: "sessions", startTime, sessions: [session] });
    }
  }

  for (const row of rows) {
    if (row.kind === "sessions") {
      row.sessions.sort((first, second) =>
        (first.placement?.roomName ?? "").localeCompare(second.placement?.roomName ?? ""),
      );
    }
  }

  // Ngày không có phiên nào (sau khi lọc) thì không hiện khung nghỉ.
  if (rows.length > 0) {
    for (const breakSlot of day.breaks) {
      rows.push({ kind: "break", startTime: breakSlot.startTime, breakSlot });
    }
  }

  rows.sort((first, second) => toMinutes(first.startTime) - toMinutes(second.startTime));
  return rows;
}

// Theo thứ tự ngày rồi giờ bắt đầu (xem theo track khi đã công bố); phiên chưa có giờ giữ thứ tự cũ, xuống cuối.
export function sortByPlacement(sessions: ProgramSession[], days: ProgramDay[]): ProgramSession[] {
  const minutesPerDay = 24 * 60;

  function getSortKey(session: ProgramSession) {
    if (!session.placement) {
      return Number.MAX_SAFE_INTEGER;
    }

    const dayIndex = days.findIndex((day) => day.id === session.placement?.dayId);
    return dayIndex * minutesPerDay + toMinutes(session.placement.startTime);
  }

  return [...sessions].sort((first, second) => getSortKey(first) - getSortKey(second));
}

// ---------- CHỮ HIỂN THỊ ----------

// "09:00:00" hoặc "09:00" → "09:00–10:00".
export function formatTimeRange(startTime: string, endTime: string): string {
  return `${startTime.slice(0, 5)}–${endTime.slice(0, 5)}`;
}

// "Thứ Năm 03/12 · 09:00–10:00 · P101".
export function formatPlacementText(
  placement: ProgramPlacement,
  days: ProgramDay[],
  language: string,
): string {
  const parts: string[] = [];
  const day = days.find((candidate) => candidate.id === placement.dayId);
  if (day) {
    parts.push(formatWeekdayShort(day.date, language));
  }

  parts.push(formatTimeRange(placement.startTime, placement.endTime), placement.roomName);
  return parts.join(" · ");
}
