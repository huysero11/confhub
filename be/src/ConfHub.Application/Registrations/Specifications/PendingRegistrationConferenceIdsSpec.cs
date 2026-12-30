using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

public sealed class PendingRegistrationConferenceIdsSpec : Specification<Registration, Guid>
{
    public PendingRegistrationConferenceIdsSpec(List<Guid> conferenceIds)
    {
        Query.Where(registration => conferenceIds.Contains(registration.ConferenceId)
            && registration.Status == RegistrationStatus.Pending);
        Query.Select(registration => registration.ConferenceId);
    }
}
