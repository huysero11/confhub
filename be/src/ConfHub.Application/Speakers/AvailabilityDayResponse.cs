using ConfHub.Application.Conferences;

namespace ConfHub.Application.Speakers;

public sealed record AvailabilityDayResponse(
    Guid DayId,
    DateOnly Date,
    TimeOnly DayStartTime,
    TimeOnly DayEndTime,
    List<BreakSlotResponse> Breaks,
    string Mode,
    List<TimeRangeResponse> Ranges);
