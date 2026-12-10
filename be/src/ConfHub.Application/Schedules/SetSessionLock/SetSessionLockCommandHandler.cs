using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Schedules.SetSessionLock;

// Ghim không đổi vị trí nên không đổi chỉ số: không cần kiểm lại cả bản.
public sealed class SetSessionLockCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<ScheduleVersion> versionRepository,
    IReadRepository<Session> sessionRepository,
    VenueClock venueClock) : IRequestHandler<SetSessionLockCommand>
{
    public async Task Handle(SetSessionLockCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var version = await versionRepository.FirstOrDefaultAsync(
            new ScheduleVersionWithItemsByIdSpec(request.VersionId), cancellationToken);
        version = ScheduleVersionAccess.EnsureInConference(version, conference.Id, request.VersionId);
        version.EnsureEditable(venueClock.UtcNow);

        var session = await sessionRepository.GetByIdAsync(request.SessionId, cancellationToken);
        if (session is null || session.ConferenceId != conference.Id)
        {
            throw new NotFoundException(nameof(Session), request.SessionId);
        }

        version.SetLocked(session.Id, request.IsLocked);
        await versionRepository.SaveChangesAsync(cancellationToken);
    }
}
