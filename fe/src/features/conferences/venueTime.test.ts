// venueTime.test.ts — hạn đăng ký luôn theo giờ nơi tổ chức (+07:00), dù máy chạy ở múi giờ khác.
import { afterEach, describe, expect, it, vi } from "vitest";
import { dayjs } from "@/lib/dayjs";
import { formatDateRange } from "./dateText";
import { fromVenueIso, toMinutes, toVenueIso } from "./venueTime";

afterEach(() => {
  vi.unstubAllEnvs();
});

describe("giờ nơi tổ chức", () => {
  it("UTC của backend → hiện đúng giờ Việt Nam và gửi lại kèm +07:00, ở mọi múi giờ máy", () => {
    for (const timeZone of ["Asia/Ho_Chi_Minh", "America/New_York", "UTC", "Pacific/Kiritimati"]) {
      // Đổi múi giờ của máy chạy test (Node đọc lại biến TZ ngay)
      vi.stubEnv("TZ", timeZone);

      const shown = fromVenueIso("2026-12-01T16:59:00Z");

      expect(shown.format("DD/MM/YYYY HH:mm")).toBe("01/12/2026 23:59");
      expect(toVenueIso(shown)).toBe("2026-12-01T23:59:00+07:00");
      expect(toVenueIso(dayjs("2027-01-05T08:00:00"))).toBe("2027-01-05T08:00:00+07:00");
      // Ngày không có giờ: múi giờ của máy không làm lệch sang ngày khác
      expect(formatDateRange("2026-12-03", "2026-12-04", "en")).toMatch(/^Dec 3\s?–\s?4, 2026$/);
    }
  });

  it("đổi giờ ra phút và ghép khoảng ngày theo ngôn ngữ", () => {
    expect(toMinutes("08:30")).toBe(510);
    expect(formatDateRange("2026-12-03", "2026-12-04", "vi")).toBe("03–04/12/2026");
    expect(formatDateRange("2026-11-30", "2026-12-02", "vi")).toBe("30/11 – 02/12/2026");
    expect(formatDateRange("2026-12-30", "2027-01-02", "vi")).toBe("30/12/2026 – 02/01/2027");
    expect(formatDateRange("2027-01-15", "2027-01-15", "vi")).toBe("15/01/2027");
    expect(formatDateRange("2026-12-03", "2026-12-04", "en")).toMatch(/^Dec 3\s?–\s?4, 2026$/);
  });
});
