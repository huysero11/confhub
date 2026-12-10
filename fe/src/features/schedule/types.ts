// types.ts — kiểu dữ liệu của API xếp lịch (G5, phía ban tổ chức — quyền Schedule.Manage).
// Ngày dạng "YYYY-MM-DD", giờ "HH:mm" (giờ nơi tổ chức); thời điểm là chuỗi ISO.
import type { BreakSlot } from "@/features/conferences/types";

// M3, M3R, M4 của chương thực nghiệm; Reschedule là bản do "Xếp lại" tạo.
export type ScheduleMethod = "LocalSearch" | "Restart" | "Annealing" | "Reschedule";
export type RunMethod = Exclude<ScheduleMethod, "Reschedule">;

export type ScheduleVersionStatus = "Running" | "Draft" | "Published" | "Superseded" | "Failed";

// H1 trùng diễn giả · H2 hết phòng · H3 trùng phòng · H4 phòng thiếu chỗ · H5 ngoài giờ rảnh / qua khung nghỉ.
export type ConstraintCode = "H1" | "H2" | "H3" | "H4" | "H5";

export type ScheduleWeights = {
  conflict: number;
  load: number;
  waste: number;
};

// ---------- DANH SÁCH BẢN ----------

// Chỉ số là lúc lưu gần nhất (sau khi chạy hoặc lần chỉnh tay gần nhất).
export type ScheduleVersionListItem = {
  id: string;
  number: number;
  status: ScheduleVersionStatus;
  method: ScheduleMethod;
  weights: ScheduleWeights;
  baseNumber: number | null;
  createdAt: string;
  publishedAt: string | null;
  durationMs: number | null;
  placedCount: number;
  sessionCount: number;
  conflictCount: number | null;
  loadStdDev: number | null;
  wastedSeats: number | null;
  objective: number | null;
};

// Danh sách theo số bản giảm dần.
export type ScheduleVersionList = {
  runningVersionId: string | null;
  publishedVersionId: string | null;
  items: ScheduleVersionListItem[];
};

// ---------- CHI TIẾT BẢN (đã kiểm lại theo dữ liệu hiện tại — BR68) ----------

export type ScheduleDay = {
  id: string;
  date: string;
  startTime: string;
  endTime: string;
  breaks: BreakSlot[];
};

export type ScheduleRoom = {
  id: string;
  name: string;
  capacity: number;
};

export type ScheduleTrack = {
  id: string;
  nameVi: string;
  nameEn: string;
  colorIndex: number;
};

export type SchedulePlacement = {
  dayId: string;
  startTime: string;
  endTime: string;
  roomId: string;
};

export type ScheduleItem = {
  sessionId: string;
  titleVi: string;
  titleEn: string;
  trackId: string | null;
  durationMinutes: number;
  // Quy mô BTC nhập, không có thì số người đã duyệt quan tâm (sizeIsEstimated = true).
  size: number;
  sizeIsEstimated: boolean;
  interestCount: number;
  speakers: { id: string; fullName: string }[];
  placement: SchedulePlacement | null;
  isLocked: boolean;
  // Mã → số mốc bị chặn, vd { H1: 6, H5: 30 }; { RoomRemoved: 1 } khi phòng bị xóa; null khi BTC tự bỏ ra.
  unplacedReason: Record<string, number> | null;
  // Phiên thêm sau lần chạy, chưa có dòng trong bản.
  isNew: boolean;
  // Vị trí ở bản gốc khi phiên bị dời (nhãn "Đã dời" — BR79).
  basePlacement: SchedulePlacement | null;
};

export type ScheduleViolation = {
  code: ConstraintCode;
  sessionIds: string[];
};

export type ScheduleMetrics = {
  sessionCount: number;
  placedCount: number;
  conflictCount: number;
  loadStdDev: number;
  wastedSeats: number;
  objective: number;
  // Tỷ lệ 0–1.
  noLossAttendeeRate: number;
  roomFillRate: number;
  violationCount: number;
  // Số phiên bị dời so với bản gốc; null khi bản không có bản gốc.
  disruptedCount: number | null;
};

// Hộp xác nhận công bố (chỉ bản nháp có).
export type PublishCheck = {
  unplacedCount: number;
  violationCount: number;
  isFirstPublish: boolean;
  changedSessionCount: number;
  recipientCount: number;
};

// Bản đang chạy / lỗi: các danh sách rỗng, metrics null.
export type ScheduleVersionDetail = {
  id: string;
  number: number;
  status: ScheduleVersionStatus;
  method: ScheduleMethod;
  weights: ScheduleWeights;
  baseVersionId: string | null;
  baseNumber: number | null;
  createdAt: string;
  publishedAt: string | null;
  durationMs: number | null;
  days: ScheduleDay[];
  rooms: ScheduleRoom[];
  tracks: ScheduleTrack[];
  items: ScheduleItem[];
  violations: ScheduleViolation[];
  metrics: ScheduleMetrics | null;
  publishCheck: PublishCheck | null;
};

// ---------- GỬI / NHẬN KHI THAO TÁC ----------

export type RunScheduleRequest = {
  method: RunMethod;
  weights: ScheduleWeights;
};

// Chạy mới và xếp lại cùng trả dạng này (202).
export type RunScheduleResponse = {
  id: string;
  number: number;
  status: ScheduleVersionStatus;
};

// Ô gợi ý khi kéo (BR71): codes rỗng = đặt được.
export type PlacementCell = {
  dayId: string;
  startTime: string;
  roomId: string;
  codes: ConstraintCode[];
};

export type PlacementOptions = {
  cells: PlacementCell[];
};

export type PlacementRequest = {
  dayId: string;
  startTime: string;
  roomId: string;
};

export type PublishResponse = {
  versionId: string;
  conferenceStatus: string;
  changedSessionCount: number;
  recipientCount: number;
};
