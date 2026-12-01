using Ardalis.Specification;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Sessions.Specifications;

public sealed class SessionIdsByConferenceSpec : Specification<Session, Guid>
{
    public SessionIdsByConferenceSpec(Guid conferenceId)
    {
        Query.Where(session => session.ConferenceId == conferenceId);
        Query.Select(session => session.Id);
    }
}
