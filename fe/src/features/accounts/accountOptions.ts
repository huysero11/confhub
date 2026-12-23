// accountOptions.ts — các tab, vai trò và giới hạn nhập của màn Tài khoản.
import type { RoleCode } from "@/lib/authSession";
import type { AccountTab } from "./types";

export const accountTabs: AccountTab[] = ["PendingApproval", "Active", "Locked", "All"];

export const accountRoles: RoleCode[] = ["Attendee", "Organizer", "Supplier", "Staff", "Admin"];

// Khớp RejectAccountCommandValidator của backend.
export const MAX_REJECT_REASON_LENGTH = 500;
