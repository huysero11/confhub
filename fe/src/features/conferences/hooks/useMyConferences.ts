// useMyConferences.ts — hook đọc danh sách hội nghị do BTC đang đăng nhập tổ chức.
import { useQuery } from "@tanstack/react-query";
import { getMyConferences } from "../api";
import { conferenceKeys } from "../queryKeys";

export function useMyConferences() {
  return useQuery({
    queryKey: conferenceKeys.list(),
    queryFn: getMyConferences,
  });
}
