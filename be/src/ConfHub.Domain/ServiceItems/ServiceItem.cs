using ConfHub.Domain.Accounts;
using ConfHub.Domain.Common;

namespace ConfHub.Domain.ServiceItems;

public sealed class ServiceItem : BaseEntity, IAggregateRoot
{
    public const int MaxPerConference = 30;
    public const int MaxNameLength = 100;
    public const decimal MaxUnitPrice = 100_000_000m;
    public const int MaxQuantityPerRoom = 50;
    public const int MaxAvailableQuantity = 1_000;

    private ServiceItem()
    {
    }

    public Guid ConferenceId { get; private set; }
    public string NameVi { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public ServiceItemKind Kind { get; private set; }
    public decimal UnitPrice { get; private set; }

    // Hai số chỉ có ở hàng cho thuê; hàng tiêu hao luôn null.
    // QuantityPerRoom: một phòng đang có phiên cần mấy cái; phòng trống không tính.
    public int? QuantityPerRoom { get; private set; }
    public int? AvailableQuantity { get; private set; }

    public Guid SupplierId { get; private set; }

    // Chỉ để đọc (hiện tên nhà cung cấp); không hàm nào đổi User qua đây.
    public User Supplier { get; private set; } = null!;

    // Loại chỉ đặt lúc tạo, Update không đổi được: khung nghỉ và yêu cầu thiết bị đã dựa vào loại (BR91).
    public static ServiceItem Create(Guid conferenceId, ServiceItemKind kind, ServiceItemDetails details)
    {
        var serviceItem = new ServiceItem
        {
            ConferenceId = conferenceId,
            Kind = kind
        };
        serviceItem.Update(details);

        return serviceItem;
    }

    public void Update(ServiceItemDetails details)
    {
        NameVi = details.NameVi.Trim();
        NameEn = details.NameEn.Trim();
        UnitPrice = details.UnitPrice;
        SupplierId = details.SupplierId;

        if (Kind == ServiceItemKind.Rental)
        {
            QuantityPerRoom = details.QuantityPerRoom ?? 0;
            AvailableQuantity = details.AvailableQuantity ?? 0;
        }
    }

    // BR93, BR97: khung nghỉ chỉ nhận hàng tiêu hao, yêu cầu thiết bị chỉ nhận hàng cho thuê.
    public void EnsureKind(ServiceItemKind requiredKind)
    {
        if (Kind != requiredKind)
        {
            throw new DomainException(ServiceErrorCodes.ServiceItemKindMismatch, $"This action needs a {requiredKind} item.");
        }
    }
}
