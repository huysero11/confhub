using MediatR;

namespace ConfHub.Application.PublicConferences.GetPublicSession;

public sealed record GetPublicSessionQuery(Guid ConferenceId, Guid SessionId) : IRequest<PublicSessionResponse>;
