// api.ts — gọi API loại vé của một hội nghị (quyền Ticket.Manage).
import { apiClient } from "@/lib/apiClient";
import type { TicketType, TicketTypeRequest, TicketTypeUpdateResponse } from "./types";

function ticketTypesPath(conferenceId: string) {
  return `/manage/conferences/${conferenceId}/ticket-types`;
}

// Backend trả theo thứ tự tạo.
export async function getTicketTypes(conferenceId: string) {
  const response = await apiClient.get<TicketType[]>(ticketTypesPath(conferenceId));

  return response.data;
}

export async function addTicketType(conferenceId: string, request: TicketTypeRequest) {
  await apiClient.post(ticketTypesPath(conferenceId), request);
}

export async function updateTicketType(
  conferenceId: string,
  ticketTypeId: string,
  request: TicketTypeRequest,
) {
  const response = await apiClient.put<TicketTypeUpdateResponse>(
    `${ticketTypesPath(conferenceId)}/${ticketTypeId}`,
    request,
  );

  return response.data;
}

export async function deleteTicketType(conferenceId: string, ticketTypeId: string) {
  await apiClient.delete(`${ticketTypesPath(conferenceId)}/${ticketTypeId}`);
}
