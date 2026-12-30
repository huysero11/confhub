using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

public sealed class ApprovedRegistrationsWithoutVoucherSpec : Specification<Registration>
{
    public ApprovedRegistrationsWithoutVoucherSpec(Guid conferenceId, Guid breakSlotId)
    {
        Query.Where(registration => registration.ConferenceId == conferenceId
            && registration.Status == RegistrationStatus.Approved
            && !registration.Vouchers.Any(voucher => voucher.BreakSlotId == breakSlotId));
        Query.Include(registration => registration.Vouchers);
    }
}
