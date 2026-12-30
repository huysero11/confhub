using ConfHub.Domain.Conferences;

namespace ConfHub.Application.Conferences;

// Khung nghỉ cho trang quản lý. Tách khỏi BreakSlotResponse vì kiểu đó còn dùng cho chương trình công khai:
// số voucher không được lộ ra ngoài.
public sealed record ConferenceBreakResponse(
    Guid Id,
    string Name,
    TimeOnly StartTime,
    TimeOnly EndTime,
    Guid? ServiceItemId,
    bool IsServiceOptional,
    int VoucherCount)
{
    public static ConferenceBreakResponse FromBreakSlot(BreakSlot breakSlot, int voucherCount)
    {
        return new ConferenceBreakResponse(
            breakSlot.Id,
            breakSlot.Name,
            breakSlot.Time.Start,
            breakSlot.Time.End,
            breakSlot.ServiceItemId,
            breakSlot.IsServiceOptional,
            voucherCount);
    }
}
