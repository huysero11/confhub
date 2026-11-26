// conferenceFixtures.ts — dữ liệu mẫu dùng chung cho test các màn quản lý hội nghị (G3).
// Ngày ở năm 2027 để luôn "ở tương lai" so với lúc chạy test.
import type { SessionResponse } from "@/lib/authSession";
import type { ConferenceDetail, ConferenceListItem } from "@/features/conferences/types";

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
      breaks: [{ id: "break-1", name: "Nghỉ trưa", startTime: "11:30", endTime: "13:00" }],
    },
    {
      id: "day-2",
      date: "2027-12-03",
      startTime: "08:00",
      endTime: "12:00",
      availabilityCount: 2,
      breaks: [{ id: "break-2", name: "Tea break sáng", startTime: "10:00", endTime: "10:15" }],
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
};

export const conferencePath = "/manage/conferences/conf-1";
