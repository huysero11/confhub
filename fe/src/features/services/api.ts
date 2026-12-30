// api.ts — gọi API dịch vụ của một hội nghị (quyền Service.Manage).
import { apiClient } from "@/lib/apiClient";
import type {
  AddEquipmentRequest,
  BreakServiceRequest,
  CreateServiceItemRequest,
  EquipmentRequest,
  ReviewEquipmentRequest,
  ServiceItem,
  Supplier,
  UpdateServiceItemRequest,
} from "./types";

function conferencePath(conferenceId: string) {
  return `/manage/conferences/${conferenceId}`;
}

// ---------- DANH MỤC ----------

export async function getSuppliers(conferenceId: string) {
  const response = await apiClient.get<Supplier[]>(`${conferencePath(conferenceId)}/suppliers`);

  return response.data;
}

export async function getServiceItems(conferenceId: string) {
  const response = await apiClient.get<ServiceItem[]>(
    `${conferencePath(conferenceId)}/service-items`,
  );

  return response.data;
}

export async function addServiceItem(conferenceId: string, request: CreateServiceItemRequest) {
  await apiClient.post(`${conferencePath(conferenceId)}/service-items`, request);
}

export async function updateServiceItem(
  conferenceId: string,
  serviceItemId: string,
  request: UpdateServiceItemRequest,
) {
  await apiClient.put(`${conferencePath(conferenceId)}/service-items/${serviceItemId}`, request);
}

export async function deleteServiceItem(conferenceId: string, serviceItemId: string) {
  await apiClient.delete(`${conferencePath(conferenceId)}/service-items/${serviceItemId}`);
}

// ---------- SUẤT TRONG KHUNG NGHỈ ----------

function breakServicePath(conferenceId: string, dayId: string, breakId: string) {
  return `${conferencePath(conferenceId)}/days/${dayId}/breaks/${breakId}/service`;
}

export async function setBreakService(
  conferenceId: string,
  dayId: string,
  breakId: string,
  request: BreakServiceRequest,
) {
  await apiClient.put(breakServicePath(conferenceId, dayId, breakId), request);
}

export async function removeBreakService(conferenceId: string, dayId: string, breakId: string) {
  await apiClient.delete(breakServicePath(conferenceId, dayId, breakId));
}

// ---------- YÊU CẦU THIẾT BỊ ----------

export async function getEquipmentRequests(conferenceId: string) {
  const response = await apiClient.get<EquipmentRequest[]>(
    `${conferencePath(conferenceId)}/equipment-requests`,
  );

  return response.data;
}

export async function addEquipment(conferenceId: string, request: AddEquipmentRequest) {
  await apiClient.post(`${conferencePath(conferenceId)}/equipment-requests`, request);
}

export async function reviewEquipmentRequest(
  conferenceId: string,
  equipmentRequestId: string,
  request: ReviewEquipmentRequest,
) {
  await apiClient.put(
    `${conferencePath(conferenceId)}/equipment-requests/${equipmentRequestId}/review`,
    request,
  );
}
