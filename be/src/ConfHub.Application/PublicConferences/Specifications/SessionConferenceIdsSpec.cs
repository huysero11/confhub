using Ardalis.Specification;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.PublicConferences.Specifications;

public sealed class SessionConferenceIdsSpec : Specification<Session, Guid>
{
    public SessionConferenceIdsSpec(List<Guid> conferenceIds)
    {
        Query.Where(session => conferenceIds.Contains(session.ConferenceId));
        Query.Select(session => session.ConferenceId);
    }
}
