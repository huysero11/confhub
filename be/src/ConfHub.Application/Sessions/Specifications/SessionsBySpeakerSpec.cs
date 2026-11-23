using Ardalis.Specification;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Sessions.Specifications;

public sealed class SessionsBySpeakerSpec : Specification<Session>
{
    public SessionsBySpeakerSpec(Guid speakerId)
    {
        Query.Where(session => session.SessionSpeakers.Any(sessionSpeaker => sessionSpeaker.SpeakerId == speakerId));
        Query.Include(session => session.SessionSpeakers);
        Query.OrderBy(session => session.CreatedAt).ThenBy(session => session.Id);
    }
}
