// useServices.ts — hook đọc danh mục, nhà cung cấp và yêu cầu thiết bị của hội nghị; số yêu cầu chờ duyệt cho Badge.
import { useQuery } from "@tanstack/react-query";
import { getEquipmentRequests, getServiceItems, getSuppliers } from "../api";
import { serviceKeys } from "../queryKeys";

export function useServiceItems(conferenceId: string) {
  return useQuery({
    queryKey: serviceKeys.items(conferenceId),
    queryFn: () => getServiceItems(conferenceId),
  });
}

export function useSuppliers(conferenceId: string) {
  return useQuery({
    queryKey: serviceKeys.suppliers(conferenceId),
    queryFn: () => getSuppliers(conferenceId),
  });
}

// isEnabled = false khi người dùng không có quyền Service.Manage → không gọi API (tránh 403).
export function useEquipmentRequests(conferenceId: string, isEnabled = true) {
  return useQuery({
    queryKey: serviceKeys.equipmentRequests(conferenceId),
    queryFn: () => getEquipmentRequests(conferenceId),
    enabled: isEnabled,
  });
}

export function usePendingEquipmentCount(conferenceId: string, isEnabled = true) {
  const requests = useEquipmentRequests(conferenceId, isEnabled).data ?? [];

  return requests.filter((request) => request.status === "Pending").length;
}
