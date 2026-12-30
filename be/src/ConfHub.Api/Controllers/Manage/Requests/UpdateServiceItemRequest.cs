namespace ConfHub.Api.Controllers.Manage.Requests;

public sealed record UpdateServiceItemRequest(
    string NameVi,
    string NameEn,
    decimal UnitPrice,
    int? QuantityPerRoom,
    int? AvailableQuantity,
    Guid SupplierId);
