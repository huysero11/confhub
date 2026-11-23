using MediatR;

namespace ConfHub.Application.Sessions.GetSessions;

public sealed record GetSessionsQuery(Guid ConferenceId) : IRequest<List<SessionListItemResponse>>;
