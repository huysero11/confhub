using MediatR;

namespace ConfHub.Application.Sessions.DeleteSession;

public sealed record DeleteSessionCommand(Guid ConferenceId, Guid SessionId) : IRequest;
