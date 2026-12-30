// browseFixtures.ts — dữ liệu mẫu cho test trang công khai và người tham dự (T4.2):
// danh sách / chi tiết / chương trình / chi tiết phiên, đăng ký của tôi.
import type { MyRegistration, MyRegistrationListItem } from "@/features/attend/types";
import type {
  Program,
  PublicConferenceDetail,
  PublicConferencePage,
  PublicMeal,
  PublicSession,
} from "@/features/browse/types";

export const publicConferencePage: PublicConferencePage = {
  items: [
    {
      id: "conf-1",
      nameVi: "Công nghệ Xanh 2026",
      nameEn: "Green Tech 2026",
      venue: "Hội trường A",
      firstDate: "2026-12-03",
      lastDate: "2026-12-04",
      status: "RegistrationOpen",
      registrationCloseAt: "2026-12-01T17:00:00+07:00",
      sessionCount: 12,
      minPrice: 100000,
    },
    {
      id: "conf-2",
      nameVi: "Hội thảo Dữ liệu mở",
      nameEn: "Open Data Workshop",
      venue: "Trung tâm Hội nghị",
      firstDate: "2027-01-15",
      lastDate: "2027-01-15",
      status: "RegistrationClosed",
      registrationCloseAt: "2027-01-05T17:00:00+07:00",
      sessionCount: 8,
      minPrice: 0,
    },
  ],
  page: 1,
  pageSize: 12,
  total: 2,
};

// Một suất gồm trong vé, một suất tự chọn (T6.2). Hội nghị mẫu mặc định không có suất nào.
export const meals: PublicMeal[] = [
  {
    breakId: "break-1",
    date: "2026-12-03",
    breakName: "Nghỉ trưa",
    startTime: "12:00:00",
    endTime: "13:00:00",
    nameVi: "Cơm trưa",
    nameEn: "Lunch",
    isServiceOptional: false,
  },
  {
    breakId: "break-2",
    date: "2026-12-03",
    breakName: "Nghỉ chiều",
    startTime: "15:00:00",
    endTime: "15:15:00",
    nameVi: "Tea break",
    nameEn: "Tea break",
    isServiceOptional: true,
  },
];

export const publicConference: PublicConferenceDetail = {
  id: "conf-1",
  nameVi: "Công nghệ Xanh 2026",
  nameEn: "Green Tech 2026",
  descriptionVi: "Hội nghị về công nghệ cho phát triển bền vững.",
  descriptionEn: "A conference on technology for sustainability.",
  venue: "Hội trường A",
  status: "RegistrationOpen",
  registrationCloseAt: "2026-12-01T17:00:00+07:00",
  requireApproval: true,
  days: [
    { date: "2026-12-03", startTime: "08:00:00", endTime: "17:00:00" },
    { date: "2026-12-04", startTime: "08:00:00", endTime: "12:00:00" },
  ],
  ticketTypes: [
    {
      id: "ticket-1",
      nameVi: "Vé thường",
      nameEn: "Regular",
      price: 300000,
      remaining: 12,
      waitlistCount: 0,
    },
    {
      id: "ticket-2",
      nameVi: "Vé sinh viên",
      nameEn: "Student",
      price: 100000,
      remaining: 0,
      waitlistCount: 4,
    },
    {
      id: "ticket-3",
      nameVi: "Vé khách mời",
      nameEn: "Guest",
      price: 0,
      remaining: 0,
      waitlistCount: 0,
    },
  ],
  meals: [],
  myRegistration: null,
};

// Hai ngày của chương trình; ngày đầu nghỉ trưa 12:00–13:00.
const programDays: Program["days"] = [
  {
    id: "day-1",
    date: "2026-12-03",
    startTime: "08:00",
    endTime: "17:00",
    breaks: [{ id: "break-1", name: "Nghỉ trưa", startTime: "12:00", endTime: "13:00" }],
  },
  { id: "day-2", date: "2026-12-04", startTime: "08:00", endTime: "12:00", breaks: [] },
];

// Khách / chưa đăng ký: không có sao (myInterestSessionIds null). Chưa công bố → không có giờ.
export const guestProgram: Program = {
  isScheduled: false,
  tracks: [{ id: "track-1", nameVi: "Công nghệ", nameEn: "Technology", colorIndex: 0 }],
  days: programDays,
  sessions: [
    {
      id: "session-1",
      titleVi: "AI trong nông nghiệp",
      titleEn: "AI in agriculture",
      trackId: "track-1",
      durationMinutes: 60,
      speakers: [{ fullName: "Trần Long", organization: "Viện Công nghệ" }],
      placement: null,
    },
    {
      id: "session-2",
      titleVi: "Blockchain cho tín chỉ carbon",
      titleEn: "Blockchain for carbon credits",
      trackId: "track-1",
      durationMinutes: 45,
      speakers: [],
      placement: null,
    },
    {
      id: "session-3",
      titleVi: "Keynote: Kinh tế tuần hoàn",
      titleEn: "Keynote: Circular economy",
      trackId: null,
      durationMinutes: 90,
      speakers: [{ fullName: "Đỗ An", organization: null }],
      placement: null,
    },
  ],
  myInterestSessionIds: null,
  canEditInterests: false,
};

export const registeredProgram: Program = {
  ...guestProgram,
  myInterestSessionIds: ["session-1"],
  canEditInterests: true,
};

// Đã công bố (T5.3): phiên 1 ngày đầu 09:00–10:00 P101 (đã quan tâm), phiên 2 cùng ngày 09:30–10:15 P102 (trùng giờ
// phiên 1), phiên 3 bản công bố chưa xếp ("Đang cập nhật giờ").
export const scheduledProgram: Program = {
  ...registeredProgram,
  isScheduled: true,
  sessions: [
    {
      ...guestProgram.sessions[0]!,
      placement: { dayId: "day-1", startTime: "09:00", endTime: "10:00", roomName: "P101" },
    },
    {
      ...guestProgram.sessions[1]!,
      placement: { dayId: "day-1", startTime: "09:30", endTime: "10:15", roomName: "P102" },
    },
    { ...guestProgram.sessions[2]!, placement: null },
  ],
};

export const publicSession: PublicSession = {
  id: "session-1",
  titleVi: "AI trong nông nghiệp",
  titleEn: "AI in agriculture",
  abstractVi: "Ứng dụng thị giác máy tính để phát hiện sâu bệnh.",
  abstractEn: "Computer vision to detect crop pests.",
  track: { nameVi: "Công nghệ", nameEn: "Technology", colorIndex: 0 },
  durationMinutes: 60,
  speakers: [
    {
      fullName: "Trần Long",
      organization: "Viện Công nghệ",
      bio: "15 năm nghiên cứu AI cho nông nghiệp.",
    },
  ],
};

const pendingRegistrationItem: MyRegistrationListItem = {
  conferenceId: "conf-1",
  nameVi: "Công nghệ Xanh 2026",
  nameEn: "Green Tech 2026",
  venue: "Hội trường A",
  firstDate: "2026-12-03",
  lastDate: "2026-12-04",
  conferenceStatus: "RegistrationOpen",
  status: "Pending",
  ticketType: { nameVi: "Vé thường", nameEn: "Regular", price: 300000 },
  waitlistPosition: null,
};

export const myRegistrationItems: MyRegistrationListItem[] = [
  pendingRegistrationItem,
  {
    conferenceId: "conf-3",
    nameVi: "Kiến trúc xanh 2026",
    nameEn: "Green Architecture 2026",
    venue: "TP. Huế",
    firstDate: "2026-12-10",
    lastDate: "2026-12-11",
    conferenceStatus: "RegistrationOpen",
    status: "Waitlisted",
    ticketType: { nameVi: "Vé sinh viên", nameEn: "Student", price: 100000 },
    waitlistPosition: 2,
  },
];

export const myRegistration: MyRegistration = {
  ...pendingRegistrationItem,
  dietType: "Regular",
  allergies: ["Seafood"],
  interestSessionIds: ["session-1"],
  meals: [],
  selectedBreakIds: [],
  canEdit: true,
  canEditInterests: true,
  registeredAt: "2026-11-30T09:41:00+07:00",
};
