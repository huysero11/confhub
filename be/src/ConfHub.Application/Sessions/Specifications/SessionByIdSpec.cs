using Ardalis.Specification;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Sessions.Specifications;

public sealed class SessionByIdSpec : Specification<Session>
{
    public SessionByIdSpec(Guid sessionId)
    {
        Query.Where(session => session.Id == sessionId);
    }
}
