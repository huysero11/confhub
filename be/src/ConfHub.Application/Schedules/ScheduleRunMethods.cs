using ConfHub.Domain.Schedules;
using ConfHub.Scheduling.Improvement;
using ConfHub.Scheduling.Methods;
using ConfHub.Scheduling.Objective;
using ConfHub.Scheduling.Problem;
using ConfHub.Scheduling.Solution;

namespace ConfHub.Application.Schedules;

// Phương pháp BTC chọn được khi chạy mới (BR64). Reschedule chỉ do "Xếp lại" tạo (T5.4).
public static class ScheduleRunMethods
{
    public static bool IsRunnable(string? name)
    {
        return name == nameof(ScheduleMethod.LocalSearch)
            || name == nameof(ScheduleMethod.Restart)
            || name == nameof(ScheduleMethod.Annealing);
    }

    // Mặc định M4: trên dữ liệu sinh, xung đột ngang M3R mà nhanh khoảng 3 lần (PROJECT.md 6.10 ý 8).
    public static ScheduleMethod ParseOrDefault(string? name)
    {
        return name is null ? ScheduleMethod.Annealing : Enum.Parse<ScheduleMethod>(name);
    }

    // Tùy chọn mặc định của thư viện, Seed cố định → cùng dữ liệu, cùng tùy chọn cho cùng một lịch.
    public static SchedulingResult Run(SchedulingProblem problem, ScheduleMethod method, ObjectiveWeights weights)
    {
        var options = new ImprovementOptions();
        if (method == ScheduleMethod.LocalSearch)
        {
            return new LocalSearchScheduler(problem, options, weights).Run();
        }

        if (method == ScheduleMethod.Restart)
        {
            return new RestartScheduler(problem, options, weights).Run();
        }

        if (method == ScheduleMethod.Annealing)
        {
            return new AnnealingScheduler(problem, options, weights).Run();
        }

        throw new InvalidOperationException("Method " + method + " cannot start a new run.");
    }
}
