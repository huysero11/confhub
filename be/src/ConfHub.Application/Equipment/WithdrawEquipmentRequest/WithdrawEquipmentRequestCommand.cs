using MediatR;

namespace ConfHub.Application.Equipment.WithdrawEquipmentRequest;

public sealed record WithdrawEquipmentRequestCommand(Guid SessionId, Guid EquipmentRequestId) : IRequest;
