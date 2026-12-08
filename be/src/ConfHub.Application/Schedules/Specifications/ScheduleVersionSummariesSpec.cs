using Ardalis.Specification;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules.Specifications;

// Danh sách bản: đếm số phiên đã xếp bằng SQL, không tải các vị trí.
public sealed class ScheduleVersionSummariesSpec : Specification<ScheduleVersion, ScheduleVersionSummary>
{
    public ScheduleVersionSummariesSpec(Guid conferenceId)
    {
        Query.Where(version => version.ConferenceId == conferenceId);
        Query.OrderByDescending(version => version.Number);
        Query.Select(version => new ScheduleVersionSummary(
            version.Id,
            version.Number,
            version.Status,
            version.Method,
            version.ConflictWeight,
            version.LoadWeight,
            version.WasteWeight,
            version.BaseVersionId,
            version.CreatedAt,
            version.PublishedAt,
            version.DurationMs,
            version.Items.Count(item => item.RoomId != null),
            version.Items.Count,
            version.ConflictCount,
            version.LoadStdDev,
            version.WastedSeats,
            version.Objective));
    }
}
