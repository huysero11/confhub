using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Sessions.ReinviteSpeaker;

public sealed class ReinviteSpeakerCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<Session> sessionRepository) : IRequestHandler<ReinviteSpeakerCommand>
{
    public async Task Handle(ReinviteSpeakerCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var session = await sessionRepository.FirstOrDefaultAsync(
            new SessionWithSpeakersByIdSpec(request.SessionId), cancellationToken);
        session = SessionAccess.EnsureInConference(session, conference.Id, request.SessionId);
        if (session.FindSessionSpeaker(request.SpeakerId) is null)
        {
            throw new NotFoundException(nameof(SessionSpeaker), request.SpeakerId);
        }

        session.ReinviteSpeaker(request.SpeakerId);

        await sessionRepository.SaveChangesAsync(cancellationToken);
    }
}
