using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

public sealed class RegistrationByUserSpec : Specification<Registration>
{
    public RegistrationByUserSpec(Guid conferenceId, Guid userId)
    {
        Query.Where(registration => registration.ConferenceId == conferenceId && registration.UserId == userId);
        Query.Include(registration => registration.SessionInterests);
        Query.Include(registration => registration.Vouchers);

        // Hai danh sách con trong một câu JOIN sẽ nhân số dòng lên (10 phiên × 4 suất = 40 dòng) → tách câu truy vấn.
        Query.AsSplitQuery();
    }
}
