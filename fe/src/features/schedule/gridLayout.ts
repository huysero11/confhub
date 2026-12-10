// gridLayout.ts — phép tính của lưới lịch: phút ↔ px, mốc 30 phút, id các vùng kéo / thả của @dnd-kit.
// Một hàng của lưới = 15 phút (bước mốc của thuật toán, BR18).
import { toMinutes } from "@/features/conferences/venueTime";
import type { PlacementRequest, ScheduleDay } from "./types";

export const SLOT_MINUTES = 15;
export const ROW_HEIGHT = 14;
export const TIME_COLUMN_WIDTH = 64;

// ---------- PHÚT ↔ PX ----------

// Độ cao (px) của một khoảng phút trên lưới.
export function minutesToPx(minutes: number): number {
  return (minutes / SLOT_MINUTES) * ROW_HEIGHT;
}

// Khoảng cách (px) từ đầu ngày tới một giờ "HH:mm".
export function getTopPx(day: ScheduleDay, time: string): number {
  return minutesToPx(toMinutes(time) - toMinutes(day.startTime));
}

export function getDayHeightPx(day: ScheduleDay): number {
  return minutesToPx(toMinutes(day.endTime) - toMinutes(day.startTime));
}

// 570 → "09:30".
export function toTimeText(minutes: number): string {
  const hours = Math.floor(minutes / 60);
  const rest = minutes % 60;

  return `${String(hours).padStart(2, "0")}:${String(rest).padStart(2, "0")}`;
}

// Các mốc 30 phút trong ngày (không gồm giờ mở): nơi vẽ nhãn giờ và đường kẻ.
export function getHalfHourMarks(day: ScheduleDay): number[] {
  const marks: number[] = [];
  const end = toMinutes(day.endTime);
  for (let minute = toMinutes(day.startTime) + 30; minute < end; minute += 30) {
    marks.push(minute);
  }

  return marks;
}

// ---------- KHỐI CHỒNG GIỜ ----------

export type BlockLane = {
  lane: number;
  laneCount: number;
};

// Khối chồng giờ trong cùng một phòng (vi phạm trùng phòng — vẫn lưu được, BR70) xếp cạnh nhau để không che nhau.
// Gom các khối chồng nhau (nối tiếp) thành cụm; trong cụm mỗi khối vào làn trống đầu tiên; mọi khối của cụm
// chia đều bề ngang theo số làn của cụm. Khối không chồng ai: 1 làn, rộng cả cột.
export function getBlockLanes(
  blocks: { id: string; start: number; end: number }[],
): Map<string, BlockLane> {
  const sortedBlocks = [...blocks].sort((first, second) => first.start - second.start);
  const lanes = new Map<string, BlockLane>();
  let cluster: { id: string; lane: number }[] = [];
  let laneEnds: number[] = [];
  let clusterEnd = -1;

  function closeCluster() {
    for (const member of cluster) {
      lanes.set(member.id, { lane: member.lane, laneCount: laneEnds.length });
    }
    cluster = [];
    laneEnds = [];
  }

  for (const block of sortedBlocks) {
    if (block.start >= clusterEnd) {
      closeCluster();
    }
    clusterEnd = Math.max(clusterEnd, block.end);

    let lane = laneEnds.findIndex((laneEnd) => laneEnd <= block.start);
    if (lane === -1) {
      lane = laneEnds.length;
      laneEnds.push(block.end);
    } else {
      laneEnds[lane] = block.end;
    }
    cluster.push({ id: block.id, lane });
  }
  closeCluster();

  return lanes;
}

// ---------- ID VÙNG KÉO / THẢ ----------

export const UNPLACED_ZONE_ID = "unplaced";

export function getSessionDragId(sessionId: string): string {
  return `session|${sessionId}`;
}

export function getCellId(cell: PlacementRequest): string {
  return `cell|${cell.dayId}|${cell.startTime}|${cell.roomId}`;
}

// "cell|day-1|09:00|room-1" → { dayId, startTime, roomId }; id khác → null.
export function parseCellId(id: string): PlacementRequest | null {
  const parts = id.split("|");
  if (parts.length !== 4 || parts[0] !== "cell") {
    return null;
  }

  return { dayId: parts[1], startTime: parts[2], roomId: parts[3] };
}

export function getDayTabId(dayId: string): string {
  return `day|${dayId}`;
}

// "day|day-2" → "day-2"; id khác → null.
export function parseDayTabId(id: string): string | null {
  const parts = id.split("|");
  if (parts.length !== 2 || parts[0] !== "day") {
    return null;
  }

  return parts[1];
}
