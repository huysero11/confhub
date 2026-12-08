namespace ConfHub.Application.Schedules;

public sealed record ScheduleViolationResponse(string Code, List<Guid> SessionIds);
