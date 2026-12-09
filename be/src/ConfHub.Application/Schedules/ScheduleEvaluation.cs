using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules;

public sealed record ScheduleEvaluation(List<ScheduleViolationResponse> Violations, ScheduleMetricsResponse Metrics)
{
    // C, B, S, f để lưu vào bản sau khi chỉnh tay (BR68).
    public ScheduleScore ToScore()
    {
        return new ScheduleScore(Metrics.ConflictCount, Metrics.LoadStdDev, Metrics.WastedSeats, Metrics.Objective);
    }
}
