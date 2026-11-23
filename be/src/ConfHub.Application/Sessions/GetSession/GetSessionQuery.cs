using MediatR;

namespace ConfHub.Application.Sessions.GetSession;

public sealed record GetSessionQuery(Guid ConferenceId, Guid SessionId) : IRequest<SessionDetailResponse>;
