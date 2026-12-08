namespace ConfHub.Application.Schedules;

public sealed record SchedulePlacementResponse(Guid DayId, TimeOnly StartTime, TimeOnly EndTime, Guid RoomId);
