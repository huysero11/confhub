using MediatR;

namespace ConfHub.Application.Equipment.ReviewEquipmentRequest;

// Quantity null = giữ số lượng đang có.
public sealed record ReviewEquipmentRequestCommand(
    Guid ConferenceId,
    Guid EquipmentRequestId,
    bool IsApproved,
    int? Quantity) : IRequest;
