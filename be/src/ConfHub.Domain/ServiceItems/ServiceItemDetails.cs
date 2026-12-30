namespace ConfHub.Domain.ServiceItems;

public sealed record ServiceItemDetails(
    string NameVi,
    string NameEn,
    decimal UnitPrice,
    int? QuantityPerRoom,
    int? AvailableQuantity,
    Guid SupplierId);
