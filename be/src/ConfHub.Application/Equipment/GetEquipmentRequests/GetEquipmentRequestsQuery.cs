using MediatR;

namespace ConfHub.Application.Equipment.GetEquipmentRequests;

public sealed record GetEquipmentRequestsQuery(Guid ConferenceId) : IRequest<List<EquipmentRequestResponse>>;
