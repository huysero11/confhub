using ConfHub.Domain.Common;

namespace ConfHub.Domain.Registrations;

// Phiếu cho một suất trong một khung nghỉ. Thuộc aggregate Registration: chỉ thêm / xóa qua Registration.
// Chỉ có hiệu lực khi đăng ký Approved (BR96).
public sealed class Voucher : BaseEntity
{
    internal Voucher(Guid registrationId, Guid breakSlotId)
    {
        RegistrationId = registrationId;
        BreakSlotId = breakSlotId;

        // Mã trên QR voucher (G7) sinh cùng cách với mã vé: ngẫu nhiên, không đoán được.
        Code = TicketCodeGenerator.Generate();
    }

    private Voucher()
    {
    }

    public Guid RegistrationId { get; private set; }
    public Guid BreakSlotId { get; private set; }
    public string Code { get; private set; } = string.Empty;
}
