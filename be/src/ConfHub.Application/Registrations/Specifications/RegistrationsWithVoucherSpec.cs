using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

public sealed class RegistrationsWithVoucherSpec : Specification<Registration>
{
    public RegistrationsWithVoucherSpec(Guid breakSlotId)
    {
        Query.Where(registration => registration.Vouchers.Any(voucher => voucher.BreakSlotId == breakSlotId));
        Query.Include(registration => registration.Vouchers);
    }
}
