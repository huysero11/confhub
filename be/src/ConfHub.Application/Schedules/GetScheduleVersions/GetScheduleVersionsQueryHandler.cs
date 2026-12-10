using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using MediatR;

namespace ConfHub.Application.Schedules.GetScheduleVersions;

public sealed class GetScheduleVersionsQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<ScheduleVersion> versionRepository,
    VenueClock venueClock) : IRequestHandler<GetScheduleVersionsQuery, ScheduleVersionListResponse>
{
    public async Task<ScheduleVersionListResponse> Handle(GetScheduleVersionsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var summaries = await versionRepository.ListAsync(new ScheduleVersionSummariesSpec(conference.Id), cancellationToken);
        var numbersById = new Dictionary<Guid, int>();
        foreach (var summary in summaries)
        {
            numbersById[summary.Id] = summary.Number;
        }

        var nowUtc = venueClock.UtcNow;
        Guid? runningVersionId = null;
        Guid? publishedVersionId = null;
        var items = new List<ScheduleVersionListItemResponse>();
        foreach (var summary in summaries)
        {
            var status = ScheduleVersion.EffectiveStatus(summary.Status, summary.CreatedAt, nowUtc);
            if (status == ScheduleVersionStatus.Running)
            {
                runningVersionId = summary.Id;
            }

            if (status == ScheduleVersionStatus.Published)
            {
                publishedVersionId = summary.Id;
            }

            int? baseNumber = null;
            if (summary.BaseVersionId.HasValue && numbersById.TryGetValue(summary.BaseVersionId.Value, out var number))
            {
                baseNumber = number;
            }

            // Bản đang chạy / lỗi chưa có lịch. Bản xếp lại đang chạy giữ tạm vị trí chép từ bản gốc → không đếm.
            var placedCount = summary.PlacedCount;
            var sessionCount = summary.ItemCount;
            if (status == ScheduleVersionStatus.Running || status == ScheduleVersionStatus.Failed)
            {
                placedCount = 0;
                sessionCount = 0;
            }

            var weights = new ScheduleWeightsResponse(summary.ConflictWeight, summary.LoadWeight, summary.WasteWeight);
            items.Add(new ScheduleVersionListItemResponse(
                summary.Id,
                summary.Number,
                status.ToString(),
                summary.Method.ToString(),
                weights,
                baseNumber,
                summary.CreatedAt,
                summary.PublishedAt,
                summary.DurationMs,
                placedCount,
                sessionCount,
                summary.ConflictCount,
                summary.LoadStdDev,
                summary.WastedSeats,
                summary.Objective));
        }

        return new ScheduleVersionListResponse(runningVersionId, publishedVersionId, items);
    }
}
