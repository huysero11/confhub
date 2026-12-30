// permissions.ts — tên các quyền nghiệp vụ (trùng hằng số quyền của backend) và hàm kiểm tra quyền.
// Quyền nằm trong CurrentUser.permissions (đọc từ JWT khi đăng nhập / làm mới phiên).
import type { CurrentUser } from "@/lib/authSession";

export const Permissions = {
  ConferenceManage: "Conference.Manage",
  RoomManage: "Room.Manage",
  SessionManage: "Session.Manage",
  SpeakerManage: "Speaker.Manage",
  TicketManage: "Ticket.Manage",
  RegistrationManage: "Registration.Manage",
  ScheduleManage: "Schedule.Manage",
  ServiceManage: "Service.Manage",
  AccountManage: "Account.Manage",
} as const;

export type Permission = (typeof Permissions)[keyof typeof Permissions];

// Chưa đăng nhập (user null) thì coi như không có quyền nào.
export function hasPermission(user: CurrentUser | null | undefined, permission: Permission) {
  if (!user) {
    return false;
  }

  return user.permissions.includes(permission);
}
