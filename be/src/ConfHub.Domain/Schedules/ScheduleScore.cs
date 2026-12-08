namespace ConfHub.Domain.Schedules;

// C, B, S và f của một bản lịch lúc lưu (PROJECT.md mục 6.3).
public sealed record ScheduleScore(int ConflictCount, double LoadStdDev, int WastedSeats, double Objective);
