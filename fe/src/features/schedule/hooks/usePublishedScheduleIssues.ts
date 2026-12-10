// usePublishedScheduleIssues.ts — hook kiểm bản đang công bố theo dữ liệu hiện tại (BR78): còn bao nhiêu vi phạm,
// bao nhiêu phiên chưa có giờ (thêm sau / mất phòng / mất ngày). Sidebar (chấm đỏ), Tổng quan và trang Lịch
// cùng đọc một chi tiết trong cache. Trả null khi chưa công bố hoặc đang tải.
import { useScheduleVersion, useScheduleVersions } from "./useScheduleVersions";

export function usePublishedScheduleIssues(conferenceId: string, isEnabled = true) {
  const versionsQuery = useScheduleVersions(conferenceId, isEnabled);
  const publishedVersionId = isEnabled ? (versionsQuery.data?.publishedVersionId ?? null) : null;
  const publishedQuery = useScheduleVersion(conferenceId, publishedVersionId);
  const publishedVersion = publishedQuery.data;

  if (!publishedVersion) {
    return null;
  }

  let unplacedCount = 0;
  for (const item of publishedVersion.items) {
    if (!item.placement) {
      unplacedCount++;
    }
  }

  const violationCount = publishedVersion.violations.length;

  return {
    publishedVersion,
    violationCount,
    unplacedCount,
    hasIssues: violationCount > 0 || unplacedCount > 0,
  };
}
