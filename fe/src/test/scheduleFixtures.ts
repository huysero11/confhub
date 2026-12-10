// scheduleFixtures.ts — dữ liệu mẫu cho test trang Lịch (G5): hội nghị đã đóng đăng ký, các bản lịch, chi tiết bản.
// Ngày 02–03/12/2027 như conferenceFixtures; 2 phòng, 3 phiên (A, B đã xếp, C chưa xếp vì hết phòng).
import type { SessionResponse } from "@/lib/authSession";
import type { ConferenceDetail } from "@/features/conferences/types";
import type {
  ScheduleItem,
  ScheduleMetrics,
  ScheduleVersionDetail,
  ScheduleVersionList,
  ScheduleVersionListItem,
} from "@/features/schedule/types";
import { conferenceDetail, fullOrganizerSession } from "./conferenceFixtures";

export const scheduleOrganizerSession: SessionResponse = {
  ...fullOrganizerSession,
  user: {
    ...fullOrganizerSession.user,
    permissions: [...fullOrganizerSession.user.permissions, "Schedule.Manage"],
  },
};

export const closedConference: ConferenceDetail = {
  ...conferenceDetail,
  status: "RegistrationClosed",
};

export const scheduledConference: ConferenceDetail = {
  ...conferenceDetail,
  status: "Scheduled",
};

// ---------- CÁC BẢN ----------

const baseListItem: ScheduleVersionListItem = {
  id: "version-3",
  number: 3,
  status: "Draft",
  method: "Annealing",
  weights: { conflict: 0.7, load: 0.2, waste: 0.1 },
  baseNumber: null,
  createdAt: "2027-12-01T09:05:00",
  publishedAt: null,
  durationMs: 1800,
  placedCount: 2,
  sessionCount: 3,
  conflictCount: 5,
  loadStdDev: 0.62,
  wastedSeats: 140,
  objective: 0.141,
};

export const draftVersionList: ScheduleVersionList = {
  runningVersionId: null,
  publishedVersionId: "version-2",
  items: [
    baseListItem,
    {
      ...baseListItem,
      id: "version-2",
      number: 2,
      status: "Published",
      publishedAt: "2027-12-01T02:12:00",
      placedCount: 3,
      conflictCount: 7,
    },
  ],
};

export const publishedOnlyList: ScheduleVersionList = {
  runningVersionId: null,
  publishedVersionId: "version-2",
  items: [draftVersionList.items[1]],
};

// ---------- CHI TIẾT BẢN ----------

const itemA: ScheduleItem = {
  sessionId: "session-1",
  titleVi: "AI trong nông nghiệp",
  titleEn: "AI in agriculture",
  trackId: "track-1",
  durationMinutes: 60,
  size: 42,
  sizeIsEstimated: true,
  interestCount: 42,
  speakers: [{ id: "speaker-1", fullName: "Trần Long" }],
  placement: { dayId: "day-1", startTime: "09:00", endTime: "10:00", roomId: "room-1" },
  isLocked: false,
  unplacedReason: null,
  isNew: false,
  basePlacement: null,
};

const itemB: ScheduleItem = {
  ...itemA,
  sessionId: "session-2",
  titleVi: "Kinh tế tuần hoàn",
  titleEn: "Circular economy",
  trackId: "track-2",
  speakers: [],
  placement: { dayId: "day-1", startTime: "09:00", endTime: "10:00", roomId: "room-2" },
};

const itemC: ScheduleItem = {
  ...itemA,
  sessionId: "session-3",
  titleVi: "Nông nghiệp tuần hoàn",
  titleEn: "Circular agriculture",
  trackId: null,
  speakers: [],
  placement: null,
  unplacedReason: { H2: 6, H5: 2 },
};

const draftMetrics: ScheduleMetrics = {
  sessionCount: 3,
  placedCount: 2,
  conflictCount: 5,
  loadStdDev: 0.62,
  wastedSeats: 140,
  objective: 0.141,
  noLossAttendeeRate: 0.92,
  roomFillRate: 0.78,
  violationCount: 0,
  disruptedCount: null,
};

export const draftDetail: ScheduleVersionDetail = {
  id: "version-3",
  number: 3,
  status: "Draft",
  method: "Annealing",
  weights: { conflict: 0.7, load: 0.2, waste: 0.1 },
  baseVersionId: null,
  baseNumber: null,
  createdAt: "2027-12-01T09:05:00",
  publishedAt: null,
  durationMs: 1800,
  days: [
    {
      id: "day-1",
      date: "2027-12-02",
      startTime: "08:00",
      endTime: "17:00",
      breaks: [{ id: "break-1", name: "Nghỉ trưa", startTime: "11:30", endTime: "13:00" }],
    },
    { id: "day-2", date: "2027-12-03", startTime: "08:00", endTime: "12:00", breaks: [] },
  ],
  rooms: [
    { id: "room-1", name: "P101", capacity: 100 },
    { id: "room-2", name: "P102", capacity: 60 },
  ],
  tracks: [
    { id: "track-1", nameVi: "Công nghệ", nameEn: "Technology", colorIndex: 0 },
    { id: "track-2", nameVi: "Kinh tế", nameEn: "Economy", colorIndex: 1 },
  ],
  items: [itemA, itemB, itemC],
  violations: [],
  metrics: draftMetrics,
  publishCheck: {
    unplacedCount: 1,
    violationCount: 0,
    isFirstPublish: false,
    changedSessionCount: 0,
    recipientCount: 0,
  },
};

// Bản nháp đủ điều kiện công bố: C đã có chỗ ngày 2.
export const readyDraftDetail: ScheduleVersionDetail = {
  ...draftDetail,
  items: [
    itemA,
    itemB,
    {
      ...itemC,
      placement: { dayId: "day-2", startTime: "09:00", endTime: "10:00", roomId: "room-1" },
      unplacedReason: null,
    },
  ],
  metrics: { ...draftMetrics, placedCount: 3 },
  publishCheck: {
    unplacedCount: 0,
    violationCount: 0,
    isFirstPublish: false,
    changedSessionCount: 1,
    recipientCount: 41,
  },
};

// Bản đang công bố mà dữ liệu đã đổi: A vi phạm H5; A đang ghim.
export const stalePublishedDetail: ScheduleVersionDetail = {
  ...readyDraftDetail,
  id: "version-2",
  number: 2,
  status: "Published",
  publishedAt: "2027-12-01T02:12:00",
  items: [{ ...itemA, isLocked: true }, itemB, readyDraftDetail.items[2]],
  violations: [{ code: "H5", sessionIds: ["session-1"] }],
  metrics: { ...draftMetrics, placedCount: 3, violationCount: 1 },
  publishCheck: null,
};
