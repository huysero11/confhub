using ConfHub.Application.Common;
using MediatR;

namespace ConfHub.Application.ServiceItems.CreateServiceItem;

public sealed record CreateServiceItemCommand(
    Guid ConferenceId,
    string Kind,
    string NameVi,
    string NameEn,
    decimal UnitPrice,
    int? QuantityPerRoom,
    int? AvailableQuantity,
    Guid SupplierId) : IRequest<CreatedIdResponse>;
