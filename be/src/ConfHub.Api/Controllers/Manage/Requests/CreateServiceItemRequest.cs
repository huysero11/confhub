namespace ConfHub.Api.Controllers.Manage.Requests;

public sealed record CreateServiceItemRequest(
    string Kind,
    string NameVi,
    string NameEn,
    decimal UnitPrice,
    int? QuantityPerRoom,
    int? AvailableQuantity,
    Guid SupplierId);
