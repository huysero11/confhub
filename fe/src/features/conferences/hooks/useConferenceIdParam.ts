// useConferenceIdParam.ts — hook đọc :conferenceId trên địa chỉ của các trang trong một hội nghị.
// Route nào dùng trang này cũng có :conferenceId; thiếu là khai route sai → báo lỗi ngay.
import { useParams } from "react-router";

export function useConferenceIdParam() {
  const { conferenceId } = useParams();

  if (!conferenceId) {
    throw new Error("Route thiếu tham số :conferenceId");
  }

  return conferenceId;
}
