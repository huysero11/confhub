using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules;

public sealed record ScheduleWeightsResponse(double Conflict, double Load, double Waste)
{
    public static ScheduleWeightsResponse FromWeights(ScheduleWeights weights)
    {
        return new ScheduleWeightsResponse(weights.Conflict, weights.Load, weights.Waste);
    }
}
