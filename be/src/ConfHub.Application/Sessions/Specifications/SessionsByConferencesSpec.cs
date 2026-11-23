using Ardalis.Specification;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Sessions.Specifications;

public sealed class SessionsByConferencesSpec : Specification<Session>
{
    public SessionsByConferencesSpec(List<Guid> conferenceIds)
    {
        Query.Where(session => conferenceIds.Contains(session.ConferenceId));
        Query.Include(session => session.SessionSpeakers);
    }
}
