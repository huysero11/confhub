using ConfHub.Application.Common;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Sessions.CreateSession;

public sealed class CreateSessionCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<Track> trackRepository,
    IRepository<Session> sessionRepository) : IRequestHandler<CreateSessionCommand, CreatedIdResponse>
{
    public async Task<CreatedIdResponse> Handle(CreateSessionCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();
        await SessionAccess.EnsureTrackInConferenceAsync(trackRepository, conference.Id, request.TrackId, cancellationToken);

        var details = new SessionDetails(
            request.TrackId,
            request.TitleVi,
            request.TitleEn,
            request.AbstractVi,
            request.AbstractEn,
            request.DurationMinutes,
            request.ExpectedSize);
        var session = Session.Create(conference.Id, details);

        await sessionRepository.AddAsync(session, cancellationToken);
        return new CreatedIdResponse(session.Id);
    }
}
