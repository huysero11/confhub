namespace ConfHub.Application.Schedules;

public sealed record ScheduleEvaluation(List<ScheduleViolationResponse> Violations, ScheduleMetricsResponse Metrics);
