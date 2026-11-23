using Ardalis.Specification;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Sessions.Specifications;

public sealed class SessionsByConferenceSpec : Specification<Session>
{
    public SessionsByConferenceSpec(Guid conferenceId)
    {
        Query.Where(session => session.ConferenceId == conferenceId);
        Query.Include(session => session.SessionSpeakers);
        Query.OrderBy(session => session.CreatedAt).ThenBy(session => session.Id);
    }
}
