namespace ConfHub.Domain.Schedules;

// Trọng số của một lần chạy: xung đột nguyện vọng, cân bằng tải, lãng phí sức chứa (BR64).
public sealed record ScheduleWeights(double Conflict, double Load, double Waste)
{
    public static ScheduleWeights Default { get; } = new(0.7, 0.2, 0.1);
}
