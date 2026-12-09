using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using MediatR;

namespace ConfHub.Application.Schedules.GetScheduleVersion;

public sealed class GetScheduleVersionQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<ScheduleVersion> versionRepository,
    ScheduleVersionDetailBuilder detailBuilder,
    VenueClock venueClock) : IRequestHandler<GetScheduleVersionQuery, ScheduleVersionDetailResponse>
{
    public async Task<ScheduleVersionDetailResponse> Handle(GetScheduleVersionQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var version = await versionRepository.FirstOrDefaultAsync(
            new ScheduleVersionWithItemsByIdSpec(request.VersionId), cancellationToken);
        version = ScheduleVersionAccess.EnsureInConference(version, conference.Id, request.VersionId);

        return await detailBuilder.BuildAsync(conference, version, venueClock.UtcNow, null, cancellationToken);
    }
}
