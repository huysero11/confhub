// useConferenceStats.ts — hook gom số liệu của màn Tổng quan và hộp xác nhận xóa hội nghị.
// Đọc từ 3 API có sẵn (chi tiết, phòng, phiên); số track đọc riêng khi mở hộp xóa.
import { useQuery } from "@tanstack/react-query";
import { useRooms } from "@/features/rooms/hooks/useRooms";
import type { Room } from "@/features/rooms/types";
import { getSessionSummaries, getTrackSummaries } from "../api";
import { conferenceKeys } from "../queryKeys";
import type { ConferenceDetail, SessionSummary } from "../types";
import { useConference } from "./useConference";

export type ConferenceStats = {
  dayCount: number;
  breakCount: number;
  roomCount: number;
  seatCount: number;
  sessionCount: number;
  // Số phiên có cảnh báo (BR30) — "cần xem".
  sessionWithWarningCount: number;
  invitationCount: number;
  // Mỗi người đếm 1 lần dù được mời nhiều phiên (giống thẻ ở danh sách hội nghị).
  invitedSpeakerCount: number;
  acceptedSpeakerCount: number;
};

// ---------- HOOK ----------

// Trả null khi một trong 3 nguồn chưa tải xong hoặc lỗi.
export function useConferenceStats(conferenceId: string) {
  const conferenceQuery = useConference(conferenceId);
  const roomsQuery = useRooms(conferenceId);
  const sessionsQuery = useQuery({
    queryKey: conferenceKeys.sessions(conferenceId),
    queryFn: () => getSessionSummaries(conferenceId),
  });

  if (!conferenceQuery.data || !roomsQuery.data || !sessionsQuery.data) {
    return null;
  }

  return countConferenceStats(conferenceQuery.data, roomsQuery.data, sessionsQuery.data);
}

// Số track: chỉ hộp xác nhận xóa cần (hộp chỉ được vẽ khi mở → lúc đó mới gọi API).
export function useTrackCount(conferenceId: string) {
  const tracksQuery = useQuery({
    queryKey: conferenceKeys.tracks(conferenceId),
    queryFn: () => getTrackSummaries(conferenceId),
  });

  return tracksQuery.data?.length;
}

// ---------- ĐẾM ----------

// Helper của useConferenceStats (cùng file): đếm bằng vòng lặp, người nhận lời gom qua Set.
function countConferenceStats(
  conference: ConferenceDetail,
  rooms: Room[],
  sessions: SessionSummary[],
): ConferenceStats {
  let breakCount = 0;
  for (const day of conference.days) {
    breakCount += day.breaks.length;
  }

  let seatCount = 0;
  for (const room of rooms) {
    seatCount += room.capacity;
  }

  let sessionWithWarningCount = 0;
  let invitationCount = 0;
  const invitedSpeakerIds = new Set<string>();
  const acceptedSpeakerIds = new Set<string>();

  for (const session of sessions) {
    if (session.warnings.length > 0) {
      sessionWithWarningCount++;
    }

    for (const speaker of session.speakers) {
      invitationCount++;
      invitedSpeakerIds.add(speaker.speakerId);
      if (speaker.invitationStatus === "Accepted") {
        acceptedSpeakerIds.add(speaker.speakerId);
      }
    }
  }

  return {
    dayCount: conference.days.length,
    breakCount,
    roomCount: rooms.length,
    seatCount,
    sessionCount: sessions.length,
    sessionWithWarningCount,
    invitationCount,
    invitedSpeakerCount: invitedSpeakerIds.size,
    acceptedSpeakerCount: acceptedSpeakerIds.size,
  };
}
