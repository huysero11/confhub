namespace ConfHub.Application.Schedules;

public sealed record ScheduleVersionListItemResponse(
    Guid Id,
    int Number,
    string Status,
    string Method,
    ScheduleWeightsResponse Weights,
    int? BaseNumber,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    int? DurationMs,
    int PlacedCount,
    int SessionCount,
    int? ConflictCount,
    double? LoadStdDev,
    int? WastedSeats,
    double? Objective);
