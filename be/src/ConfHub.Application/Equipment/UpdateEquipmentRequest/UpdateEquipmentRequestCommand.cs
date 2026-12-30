using MediatR;

namespace ConfHub.Application.Equipment.UpdateEquipmentRequest;

public sealed record UpdateEquipmentRequestCommand(Guid SessionId, Guid EquipmentRequestId, int Quantity) : IRequest;
