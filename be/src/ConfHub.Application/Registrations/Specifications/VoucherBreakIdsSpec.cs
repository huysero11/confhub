using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

// Mỗi voucher của hội nghị cho ra một BreakSlotId (một khung xuất hiện bao nhiêu lần = bấy nhiêu voucher).
public sealed class VoucherBreakIdsSpec : Specification<Registration, Guid>
{
    public VoucherBreakIdsSpec(Guid conferenceId)
    {
        Query.Where(registration => registration.ConferenceId == conferenceId);
        Query.SelectMany(registration => registration.Vouchers.Select(voucher => voucher.BreakSlotId));
    }
}
