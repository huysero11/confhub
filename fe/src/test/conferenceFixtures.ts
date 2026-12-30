// conferenceFixtures.ts — dữ liệu mẫu dùng chung cho test các màn quản lý hội nghị (G3).
// Ngày ở năm 2027 để luôn "ở tương lai" so với lúc chạy test.
import type { SessionResponse } from "@/lib/authSession";
import type { ConferenceDetail, ConferenceListItem } from "@/features/conferences/types";
import type { SessionDetail, SessionListItem, Track } from "@/features/sessions/types";
import type { Availability, ConferenceSpeaker } from "@/features/speakers/types";
import type { MyConferenceInvitations } from "@/features/speaking/types";
import type { RegistrationPage } from "@/features/registrations/types";
import type { TicketType } from "@/features/ticketTypes/types";

export const organizerSession: SessionResponse = {
  accessToken: "organizer-token",
  expiresIn: 900,
  user: {
    id: "organizer-1",
    email: "lan@example.com",
    fullName: "Mai Lan",
    role: "Organizer",
    organization: "ConfHub",
    permissions: ["Conference.Manage", "Room.Manage", "Session.Manage", "Speaker.Manage"],
  },
};

// Ban tổ chức có cả 2 quyền G4 (loại vé, đăng ký) — test của T4.3 dùng; test G3 giữ phiên trên để các màn
// cũ không gọi thêm API vé / đăng ký.
export const fullOrganizerSession: SessionResponse = {
  ...organizerSession,
  user: {
    ...organizerSession.user,
    permissions: [...organizerSession.user.permissions, "Ticket.Manage", "Registration.Manage"],
  },
};

export const attendeeSession: SessionResponse = {
  accessToken: "attendee-token",
  expiresIn: 900,
  user: {
    id: "attendee-1",
    email: "an@example.com",
    fullName: "Trần An",
    role: "Attendee",
    organization: null,
    permissions: [],
  },
};

export const conferenceDetail: ConferenceDetail = {
  id: "conf-1",
  nameVi: "Công nghệ Xanh 2027",
  nameEn: "Green Tech 2027",
  descriptionVi: null,
  descriptionEn: null,
  venue: "Hội trường A",
  registrationCloseAt: "2027-12-01T16:59:00Z",
  requireApproval: true,
  status: "Draft",
  days: [
    {
      id: "day-1",
      date: "2027-12-02",
      startTime: "08:00",
      endTime: "17:00",
      availabilityCount: 0,
      publishedSessionCount: 0,
      breaks: [
        {
          id: "break-1",
          name: "Nghỉ trưa",
          startTime: "11:30",
          endTime: "13:00",
          serviceItemId: null,
          isServiceOptional: false,
          voucherCount: 0,
        },
      ],
    },
    {
      id: "day-2",
      date: "2027-12-03",
      startTime: "08:00",
      endTime: "12:00",
      availabilityCount: 2,
      publishedSessionCount: 0,
      breaks: [
        {
          id: "break-2",
          name: "Tea break sáng",
          startTime: "10:00",
          endTime: "10:15",
          serviceItemId: null,
          isServiceOptional: false,
          voucherCount: 0,
        },
      ],
    },
  ],
};

export const conferenceListItem: ConferenceListItem = {
  id: "conf-1",
  nameVi: "Công nghệ Xanh 2027",
  nameEn: "Green Tech 2027",
  venue: "Hội trường A",
  status: "Draft",
  firstDate: "2027-12-02",
  lastDate: "2027-12-03",
  roomCount: 3,
  sessionCount: 6,
  invitedSpeakerCount: 5,
  acceptedSpeakerCount: 4,
  pendingRegistrationCount: 0,
  pendingEquipmentRequestCount: 0,
};

export const conferencePath = "/manage/conferences/conf-1";

// ---------- TRACK, PHIÊN, DIỄN GIẢ (T3.6) ----------

export const tracks: Track[] = [
  { id: "track-1", nameVi: "Công nghệ", nameEn: "Technology" },
  { id: "track-2", nameVi: "Kinh tế", nameEn: "Economy" },
];

export const sessionList: SessionListItem[] = [
  {
    id: "session-1",
    titleVi: "AI trong nông nghiệp",
    titleEn: "AI in agriculture",
    trackId: "track-1",
    durationMinutes: 60,
    expectedSize: null,
    speakers: [
      { speakerId: "speaker-1", fullName: "Trần Long", invitationStatus: "Accepted" },
      { speakerId: "speaker-2", fullName: "Nguyễn Hoa", invitationStatus: "Pending" },
    ],
    warnings: [],
    interestCount: 142,
  },
  {
    id: "session-2",
    titleVi: "Kinh tế tuần hoàn",
    titleEn: "Circular economy",
    trackId: "track-2",
    durationMinutes: 240,
    expectedSize: 150,
    speakers: [{ speakerId: "speaker-3", fullName: "Phạm Bình", invitationStatus: "Declined" }],
    warnings: ["NoRoomBigEnough", "NoSlotLongEnough", "NoAcceptedSpeaker"],
    interestCount: 0,
  },
];

export const sessionDetail: SessionDetail = {
  id: "session-1",
  titleVi: "AI trong nông nghiệp",
  titleEn: "AI in agriculture",
  abstractVi: null,
  abstractEn: null,
  trackId: "track-1",
  durationMinutes: 60,
  expectedSize: null,
  speakers: [
    {
      speakerId: "speaker-1",
      fullName: "Trần Long",
      email: "long@vidu.com",
      organization: "ĐH Nông nghiệp",
      invitationStatus: "Accepted",
    },
    {
      speakerId: "speaker-3",
      fullName: "Phạm Bình",
      email: "binh@vidu.com",
      organization: null,
      invitationStatus: "Declined",
    },
  ],
  interestCount: 142,
};

// Giờ rảnh chưa khai: mọi ngày "Cả ngày" theo giờ của ngày (như backend trả).
export const undeclaredAvailability: Availability = {
  declared: false,
  warnings: [],
  days: [
    {
      dayId: "day-1",
      date: "2027-12-02",
      dayStartTime: "08:00",
      dayEndTime: "17:00",
      breaks: [{ id: "break-1", name: "Nghỉ trưa", startTime: "11:30", endTime: "13:00" }],
      mode: "AllDay",
      ranges: [],
    },
    {
      dayId: "day-2",
      date: "2027-12-03",
      dayStartTime: "08:00",
      dayEndTime: "12:00",
      breaks: [],
      mode: "AllDay",
      ranges: [],
    },
  ],
};

export const conferenceSpeakers: ConferenceSpeaker[] = [
  {
    speakerId: "speaker-1",
    fullName: "Trần Long",
    email: "long@vidu.com",
    organization: "ĐH Nông nghiệp",
    sessions: [
      {
        sessionId: "session-1",
        titleVi: "AI trong nông nghiệp",
        titleEn: "AI in agriculture",
        invitationStatus: "Accepted",
      },
      {
        sessionId: "session-3",
        titleVi: "Blockchain cho tín chỉ carbon",
        titleEn: "Blockchain for carbon credits",
        invitationStatus: "Accepted",
      },
    ],
    availability: {
      declared: true,
      warnings: ["NoRangeLongEnough"],
      days: [
        {
          ...undeclaredAvailability.days[0],
          mode: "Ranges",
          ranges: [{ startTime: "09:00", endTime: "11:00" }],
        },
        { ...undeclaredAvailability.days[1], mode: "Unavailable", ranges: [] },
      ],
    },
  },
  {
    speakerId: "speaker-3",
    fullName: "Phạm Bình",
    email: "binh@vidu.com",
    organization: null,
    sessions: [
      {
        sessionId: "session-2",
        titleVi: "Kinh tế tuần hoàn",
        titleEn: "Circular economy",
        invitationStatus: "Declined",
      },
    ],
    availability: undeclaredAvailability,
  },
];

// ---------- LỜI MỜI CỦA DIỄN GIẢ (T3.4) ----------

// Hội nghị 1: 1 lời mời chờ phản hồi (có đồng diễn giả), 1 đã nhận lời (90 phút);
// hội nghị 2: chỉ có lời mời đã từ chối → không khai giờ rảnh được.
export const myInvitations: MyConferenceInvitations[] = [
  {
    conferenceId: "conf-1",
    nameVi: "Công nghệ Xanh 2027",
    nameEn: "Green Tech 2027",
    venue: "Hội trường A",
    firstDate: "2027-12-02",
    lastDate: "2027-12-03",
    canDeclareAvailability: true,
    availabilityDeclared: false,
    isScheduled: false,
    sessions: [
      {
        sessionId: "session-1",
        titleVi: "AI trong nông nghiệp",
        titleEn: "AI in agriculture",
        durationMinutes: 60,
        track: { nameVi: "Công nghệ", nameEn: "Technology", colorIndex: 0 },
        myStatus: "Pending",
        coSpeakers: [{ fullName: "Nguyễn Hoa", invitationStatus: "Pending" }],
        placement: null,
      },
      {
        sessionId: "session-2",
        titleVi: "Blockchain cho tín chỉ carbon",
        titleEn: "Blockchain for carbon credits",
        durationMinutes: 90,
        track: null,
        myStatus: "Accepted",
        coSpeakers: [],
        placement: null,
      },
    ],
  },
  {
    conferenceId: "conf-2",
    nameVi: "Hội thảo Dữ liệu mở 2028",
    nameEn: "Open Data Workshop 2028",
    venue: "Trung tâm Hội nghị Quốc gia",
    firstDate: "2028-01-15",
    lastDate: "2028-01-15",
    canDeclareAvailability: false,
    availabilityDeclared: false,
    isScheduled: false,
    sessions: [
      {
        sessionId: "session-9",
        titleVi: "Dữ liệu mở cho nông nghiệp",
        titleEn: "Open data for agriculture",
        durationMinutes: 45,
        track: null,
        myStatus: "Declined",
        coSpeakers: [],
        placement: null,
      },
    ],
  },
];

// ---------- LOẠI VÉ, ĐĂNG KÝ (T4.3) ----------

// Vé thường còn chỗ; vé sinh viên hết chỗ, 2 người chờ; vé khách mời miễn phí, chưa ai đăng ký.
export const ticketTypes: TicketType[] = [
  {
    id: "ticket-1",
    nameVi: "Vé thường",
    nameEn: "Regular ticket",
    price: 300000,
    quota: 250,
    heldCount: 238,
    registrationCount: 240,
    waitlistCount: 0,
  },
  {
    id: "ticket-2",
    nameVi: "Vé sinh viên",
    nameEn: "Student ticket",
    price: 100000,
    quota: 50,
    heldCount: 50,
    registrationCount: 54,
    waitlistCount: 2,
  },
  {
    id: "ticket-3",
    nameVi: "Vé khách mời",
    nameEn: "Guest ticket",
    price: 0,
    quota: 20,
    heldCount: 0,
    registrationCount: 0,
    waitlistCount: 0,
  },
];

// Tab "Chờ duyệt": 2 người chờ duyệt (đăng ký lúc 09:41 và 10:02 ngày 30/11 giờ nơi tổ chức).
export const pendingRegistrationPage: RegistrationPage = {
  items: [
    {
      id: "registration-1",
      fullName: "Nguyễn Minh",
      email: "minh@vidu.com",
      organization: "Công ty Sao Mai",
      ticketTypeId: "ticket-1",
      status: "Pending",
      dietType: "Vegetarian",
      allergies: ["Peanut"],
      interestCount: 2,
      createdAt: "2027-11-30T02:41:00Z",
      waitlistPosition: null,
    },
    {
      id: "registration-2",
      fullName: "Lê Thu Hà",
      email: "ha.le@vidu.com",
      organization: null,
      ticketTypeId: "ticket-2",
      status: "Pending",
      dietType: "Regular",
      allergies: [],
      interestCount: 4,
      createdAt: "2027-11-30T03:02:00Z",
      waitlistPosition: null,
    },
  ],
  page: 1,
  pageSize: 20,
  total: 2,
  counts: { pending: 2, approved: 252, waitlisted: 2, rejected: 3 },
  meals: { regular: 235, vegetarian: 41, seafood: 12, peanut: 5, dairy: 0, gluten: 0 },
};
