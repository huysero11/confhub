using ConfHub.Application.Common;
using MediatR;

namespace ConfHub.Application.Equipment.RequestEquipment;

public sealed record RequestEquipmentCommand(Guid SessionId, Guid ServiceItemId, int Quantity) : IRequest<CreatedIdResponse>;
