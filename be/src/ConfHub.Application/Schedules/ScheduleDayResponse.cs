using ConfHub.Application.Conferences;

namespace ConfHub.Application.Schedules;

public sealed record ScheduleDayResponse(
    Guid Id,
    DateOnly Date,
    TimeOnly StartTime,
    TimeOnly EndTime,
    List<BreakSlotResponse> Breaks);
