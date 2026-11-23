using MediatR;

namespace ConfHub.Application.Speaking.GetMyInvitations;

public sealed record GetMyInvitationsQuery : IRequest<List<MyConferenceInvitationsResponse>>;
