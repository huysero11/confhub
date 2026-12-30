using MediatR;

namespace ConfHub.Application.Equipment.GetSessionEquipment;

public sealed record GetSessionEquipmentQuery(Guid SessionId) : IRequest<SessionEquipmentResponse>;
