using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Sessions.UpdateSession;

public sealed class UpdateSessionCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<Track> trackRepository,
    IRepository<Session> sessionRepository) : IRequestHandler<UpdateSessionCommand>
{
    public async Task Handle(UpdateSessionCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var session = await sessionRepository.FirstOrDefaultAsync(new SessionByIdSpec(request.SessionId), cancellationToken);
        session = SessionAccess.EnsureInConference(session, conference.Id, request.SessionId);
        await SessionAccess.EnsureTrackInConferenceAsync(trackRepository, conference.Id, request.TrackId, cancellationToken);

        var details = new SessionDetails(
            request.TrackId,
            request.TitleVi,
            request.TitleEn,
            request.AbstractVi,
            request.AbstractEn,
            request.DurationMinutes,
            request.ExpectedSize);
        session.Update(details);

        await sessionRepository.SaveChangesAsync(cancellationToken);
    }
}
