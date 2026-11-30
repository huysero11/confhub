using MediatR;

namespace ConfHub.Application.PublicConferences.GetPublicConference;

public sealed record GetPublicConferenceQuery(Guid ConferenceId) : IRequest<PublicConferenceDetailResponse>;
