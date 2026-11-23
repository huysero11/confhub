namespace ConfHub.Application.Speakers;

public sealed record DayAvailabilityInput(Guid DayId, string Mode, List<TimeRangeInput> Ranges);
