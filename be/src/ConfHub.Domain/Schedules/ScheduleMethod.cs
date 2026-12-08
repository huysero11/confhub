namespace ConfHub.Domain.Schedules;

// M3, M3R, M4 của chương thực nghiệm (PROJECT.md mục 7); Reschedule là lần "Xếp lại" (UC19, T5.4).
public enum ScheduleMethod
{
    LocalSearch,
    Restart,
    Annealing,
    Reschedule
}
