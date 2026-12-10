using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Speakers.SetSpeakerAvailability;

public sealed class SetSpeakerAvailabilityCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<Session> sessionRepository,
    SpeakerAvailabilityService availabilityService) : IRequestHandler<SetSpeakerAvailabilityCommand, AvailabilityResponse>
{
    public async Task<AvailabilityResponse> Handle(SetSpeakerAvailabilityCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var sessions = await sessionRepository.ListAsync(new SessionsByConferenceSpec(conference.Id), cancellationToken);
        SpeakerAccess.EnsureInvited(sessions, request.SpeakerId);

        return await availabilityService.SetAsync(conference, sessions, request.SpeakerId, request.Days, cancellationToken);
    }
}
