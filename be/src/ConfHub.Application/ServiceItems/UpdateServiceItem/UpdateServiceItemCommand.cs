using MediatR;

namespace ConfHub.Application.ServiceItems.UpdateServiceItem;

public sealed record UpdateServiceItemCommand(
    Guid ConferenceId,
    Guid ServiceItemId,
    string NameVi,
    string NameEn,
    decimal UnitPrice,
    int? QuantityPerRoom,
    int? AvailableQuantity,
    Guid SupplierId) : IRequest;
