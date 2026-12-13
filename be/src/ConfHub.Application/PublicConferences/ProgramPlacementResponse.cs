namespace ConfHub.Application.PublicConferences;

public sealed record ProgramPlacementResponse(Guid DayId, TimeOnly StartTime, TimeOnly EndTime, string RoomName);
