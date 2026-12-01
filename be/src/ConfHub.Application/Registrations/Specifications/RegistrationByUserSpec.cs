using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

public sealed class RegistrationByUserSpec : Specification<Registration>
{
    public RegistrationByUserSpec(Guid conferenceId, Guid userId)
    {
        Query.Where(registration => registration.ConferenceId == conferenceId && registration.UserId == userId);
        Query.Include(registration => registration.SessionInterests);
    }
}
