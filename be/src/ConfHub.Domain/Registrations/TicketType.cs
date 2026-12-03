using ConfHub.Domain.Common;

namespace ConfHub.Domain.Registrations;

public sealed class TicketType : BaseEntity, IAggregateRoot
{
    public const int MaxPerConference = 10;
    public const int MaxNameLength = 100;
    public const decimal MaxPrice = 100_000_000m;
    public const int MaxQuota = 10_000;

    private TicketType()
    {
    }

    public Guid ConferenceId { get; private set; }
    public string NameVi { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int Quota { get; private set; }

    // Số chỗ đang giữ (đăng ký Approved + Pending — BR50). Suy ra được từ bảng đăng ký nhưng vẫn lưu
    // để làm concurrency token: hai người cùng giành chỗ cuối thì người lưu sau bị phát hiện (BR52).
    public int HeldCount { get; private set; }

    public int Remaining => Math.Max(0, Quota - HeldCount);

    public static TicketType Create(Guid conferenceId, string nameVi, string nameEn, decimal price, int quota)
    {
        var ticketType = new TicketType { ConferenceId = conferenceId };
        ticketType.Update(nameVi, nameEn, price, quota);
        return ticketType;
    }

    public void Update(string nameVi, string nameEn, decimal price, int quota)
    {
        if (quota < HeldCount)
        {
            throw new DomainException(RegistrationErrorCodes.QuotaBelowHeld, "Quota cannot be less than the seats already held.");
        }

        NameVi = nameVi.Trim();
        NameEn = nameEn.Trim();
        Price = price;
        Quota = quota;
    }

    // ---------- GIỮ CHỖ (BR50, BR52) ----------

    // Còn chỗ thì giữ một chỗ. Mọi thay đổi HeldCount đi qua 2 hàm này và lưu cùng lần với đăng ký.
    public bool TryHoldSeat()
    {
        if (HeldCount >= Quota)
        {
            return false;
        }

        HeldCount++;
        return true;
    }

    public void ReleaseSeat()
    {
        if (HeldCount == 0)
        {
            throw new InvalidOperationException("No held seat to release.");
        }

        HeldCount--;
    }
}
