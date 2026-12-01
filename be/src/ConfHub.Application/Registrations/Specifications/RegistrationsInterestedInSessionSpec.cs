using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

public sealed class RegistrationsInterestedInSessionSpec : Specification<Registration>
{
    public RegistrationsInterestedInSessionSpec(Guid sessionId)
    {
        Query.Where(registration => registration.SessionInterests.Any(sessionInterest => sessionInterest.SessionId == sessionId));
    }
}
