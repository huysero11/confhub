using ConfHub.Application.Common;
using MediatR;

namespace ConfHub.Application.Equipment.AddSessionEquipment;

public sealed record AddSessionEquipmentCommand(
    Guid ConferenceId,
    Guid SessionId,
    Guid ServiceItemId,
    int Quantity) : IRequest<CreatedIdResponse>;
