namespace ConfHub.Application.Schedules;

// Bản Running / Failed chưa có lịch: các danh sách rỗng, Metrics null. PublishCheck chỉ có ở bản Draft.
public sealed record ScheduleVersionDetailResponse(
    Guid Id,
    int Number,
    string Status,
    string Method,
    ScheduleWeightsResponse Weights,
    Guid? BaseVersionId,
    int? BaseNumber,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    int? DurationMs,
    List<ScheduleDayResponse> Days,
    List<ScheduleRoomResponse> Rooms,
    List<ScheduleTrackResponse> Tracks,
    List<ScheduleItemResponse> Items,
    List<ScheduleViolationResponse> Violations,
    ScheduleMetricsResponse? Metrics,
    SchedulePublishCheckResponse? PublishCheck);
