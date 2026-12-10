// useSelectedVersionId.ts — bản lịch đang xem nằm trên địa chỉ trang (?version=…) để tải lại / gửi link
// vẫn mở đúng bản. Không có (hoặc bản đã bị xóa) thì chọn bản mặc định.
import { useSearchParams } from "react-router";
import type { ScheduleVersionList } from "../types";

export function useSelectedVersionId(versionList: ScheduleVersionList | undefined) {
  const [searchParams, setSearchParams] = useSearchParams();
  const requestedVersionId = searchParams.get("version");

  let selectedVersionId: string | null = null;
  if (versionList) {
    let isRequestedListed = false;
    for (const version of versionList.items) {
      if (version.id === requestedVersionId) {
        isRequestedListed = true;
      }
    }

    selectedVersionId = isRequestedListed ? requestedVersionId : getDefaultVersionId(versionList);
  }

  function selectVersion(versionId: string) {
    setSearchParams((params) => {
      params.set("version", versionId);
      return params;
    });
  }

  return { selectedVersionId, selectVersion };
}

// UC16 bước 1: bản đang chạy → bản nháp mới nhất → bản đang công bố → bản mới nhất.
// Danh sách đã theo số bản giảm dần nên bản nháp gặp đầu tiên là bản mới nhất.
export function getDefaultVersionId(versionList: ScheduleVersionList): string | null {
  if (versionList.runningVersionId) {
    return versionList.runningVersionId;
  }

  for (const version of versionList.items) {
    if (version.status === "Draft") {
      return version.id;
    }
  }

  if (versionList.publishedVersionId) {
    return versionList.publishedVersionId;
  }

  return versionList.items.length > 0 ? versionList.items[0].id : null;
}
