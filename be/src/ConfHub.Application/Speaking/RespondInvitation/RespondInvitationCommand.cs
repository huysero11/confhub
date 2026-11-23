using MediatR;

namespace ConfHub.Application.Speaking.RespondInvitation;

public sealed record RespondInvitationCommand(Guid SessionId, string Response) : IRequest<RespondInvitationResponse>;
