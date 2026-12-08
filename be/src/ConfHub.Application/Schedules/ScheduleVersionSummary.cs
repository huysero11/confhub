using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules;

public sealed record ScheduleVersionSummary(
    Guid Id,
    int Number,
    ScheduleVersionStatus Status,
    ScheduleMethod Method,
    double ConflictWeight,
    double LoadWeight,
    double WasteWeight,
    Guid? BaseVersionId,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    int? DurationMs,
    int PlacedCount,
    int ItemCount,
    int? ConflictCount,
    double? LoadStdDev,
    int? WastedSeats,
    double? Objective);
