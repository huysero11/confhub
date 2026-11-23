using Ardalis.Specification;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Sessions.Specifications;

public sealed class SessionWithSpeakersByIdSpec : Specification<Session>
{
    public SessionWithSpeakersByIdSpec(Guid sessionId)
    {
        Query.Where(session => session.Id == sessionId)
            .Include(session => session.SessionSpeakers);
    }
}
