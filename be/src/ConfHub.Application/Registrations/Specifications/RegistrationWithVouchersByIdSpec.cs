using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

public sealed class RegistrationWithVouchersByIdSpec : Specification<Registration>
{
    public RegistrationWithVouchersByIdSpec(Guid registrationId)
    {
        Query.Where(registration => registration.Id == registrationId);
        Query.Include(registration => registration.Vouchers);
    }
}
