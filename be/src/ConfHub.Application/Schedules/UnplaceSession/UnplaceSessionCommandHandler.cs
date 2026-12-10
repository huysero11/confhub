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

namespace ConfHub.Application.Schedules.UnplaceSession;

public sealed class UnplaceSessionCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<ScheduleVersion> versionRepository,
    SchedulingInputLoader inputLoader,
    ScheduleVersionDetailBuilder detailBuilder,
    VenueClock venueClock) : IRequestHandler<UnplaceSessionCommand, ScheduleVersionDetailResponse>
{
    public async Task<ScheduleVersionDetailResponse> Handle(UnplaceSessionCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var version = await versionRepository.FirstOrDefaultAsync(
            new ScheduleVersionWithItemsByIdSpec(request.VersionId), cancellationToken);
        version = ScheduleVersionAccess.EnsureInConference(version, conference.Id, request.VersionId);
        var nowUtc = venueClock.UtcNow;
        version.EnsureEditable(nowUtc);

        var input = await inputLoader.LoadAsync(conference, cancellationToken);
        var session = input.FindSession(request.SessionId)
            ?? throw new NotFoundException(nameof(Session), request.SessionId);

        version.UnplaceSession(session.Id);
        var model = SchedulingModel.Build(input);
        version.UpdateScore(ScheduleEvaluator.Evaluate(model, version.Items, version.Weights).ToScore());
        await versionRepository.SaveChangesAsync(cancellationToken);

        return await detailBuilder.BuildAsync(conference, version, nowUtc, input, cancellationToken);
    }
}
