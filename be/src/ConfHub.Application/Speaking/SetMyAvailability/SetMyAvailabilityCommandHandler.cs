using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Application.Speakers;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Speaking.SetMyAvailability;

public sealed class SetMyAvailabilityCommandHandler(
    ICurrentUser currentUser,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Session> sessionRepository,
    SpeakerAvailabilityService availabilityService) : IRequestHandler<SetMyAvailabilityCommand, AvailabilityResponse>
{
    public async Task<AvailabilityResponse> Handle(SetMyAvailabilityCommand request, CancellationToken cancellationToken)
    {
        var speakerId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken)
            ?? throw new NotFoundException(nameof(Conference), request.ConferenceId);
        conference.EnsureNotFinished();

        var sessions = await sessionRepository.ListAsync(new SessionsByConferenceSpec(conference.Id), cancellationToken);
        SpeakerAccess.EnsureCanDeclare(sessions, speakerId, conference.Id);

        return await availabilityService.SetAsync(conference, sessions, speakerId, request.Days, cancellationToken);
    }
}
