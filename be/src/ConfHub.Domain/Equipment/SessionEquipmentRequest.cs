using ConfHub.Domain.Common;
using ConfHub.Domain.ServiceItems;

namespace ConfHub.Domain.Equipment;

// Số thiết bị một phiên cần thêm, ngoài mức chuẩn mỗi phòng (ServiceItem.QuantityPerRoom).
public sealed class SessionEquipmentRequest : BaseEntity, IAggregateRoot
{
    public const int MaxQuantity = 20;

    private SessionEquipmentRequest()
    {
    }

    public Guid SessionId { get; private set; }
    public Guid ServiceItemId { get; private set; }
    public int Quantity { get; private set; }
    public EquipmentRequestStatus Status { get; private set; }

    // Diễn giả xin → chờ BTC duyệt (BR97).
    public static SessionEquipmentRequest CreatePending(Guid sessionId, ServiceItem serviceItem, int quantity)
    {
        return Create(sessionId, serviceItem, quantity, EquipmentRequestStatus.Pending);
    }

    // BTC tự thêm → duyệt luôn (BR98).
    public static SessionEquipmentRequest CreateApproved(Guid sessionId, ServiceItem serviceItem, int quantity)
    {
        return Create(sessionId, serviceItem, quantity, EquipmentRequestStatus.Approved);
    }

    // ---------- DIỄN GIẢ ----------
    public void ChangeQuantity(int quantity)
    {
        EnsurePending();
        Quantity = quantity;
    }

    public void EnsurePending()
    {
        if (Status != EquipmentRequestStatus.Pending)
        {
            throw new DomainException(ServiceErrorCodes.RequestAlreadyReviewed, "The organizer has already reviewed this request.");
        }
    }

    // ---------- BAN TỔ CHỨC ----------

    // Đổi được quyết định nhiều lần (BR98) nên không kiểm trạng thái hiện tại.
    public void Review(bool isApproved, int quantity)
    {
        Status = isApproved ? EquipmentRequestStatus.Approved : EquipmentRequestStatus.Rejected;
        Quantity = quantity;
    }

    private static SessionEquipmentRequest Create(
        Guid sessionId,
        ServiceItem serviceItem,
        int quantity,
        EquipmentRequestStatus status)
    {
        serviceItem.EnsureKind(ServiceItemKind.Rental);

        return new SessionEquipmentRequest
        {
            SessionId = sessionId,
            ServiceItemId = serviceItem.Id,
            Quantity = quantity,
            Status = status
        };
    }
}
