using ConfHub.Domain.ServiceItems;

namespace ConfHub.Application.ServiceItems;

public sealed record ServiceItemResponse(
    Guid Id,
    string NameVi,
    string NameEn,
    string Kind,
    decimal UnitPrice,
    int? QuantityPerRoom,
    int? AvailableQuantity,
    Guid SupplierId,
    string SupplierName)
{
    // Cần Supplier đã được nạp.
    public static ServiceItemResponse FromServiceItem(ServiceItem serviceItem)
    {
        return new ServiceItemResponse(
            serviceItem.Id,
            serviceItem.NameVi,
            serviceItem.NameEn,
            serviceItem.Kind.ToString(),
            serviceItem.UnitPrice,
            serviceItem.QuantityPerRoom,
            serviceItem.AvailableQuantity,
            serviceItem.SupplierId,
            serviceItem.Supplier.Organization ?? serviceItem.Supplier.FullName);
    }
}
