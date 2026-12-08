namespace ConfHub.Application.Schedules;

public sealed record ScheduleVersionListResponse(
    Guid? RunningVersionId,
    Guid? PublishedVersionId,
    List<ScheduleVersionListItemResponse> Items);
