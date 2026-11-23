using Ardalis.Specification;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Sessions.Specifications;

public sealed class SessionsByTrackSpec : Specification<Session>
{
    public SessionsByTrackSpec(Guid trackId)
    {
        Query.Where(session => session.TrackId == trackId);
    }
}
