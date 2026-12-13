namespace ConfHub.Application.Speaking;

public sealed record MySessionPlacementResponse(DateOnly Date, TimeOnly StartTime, TimeOnly EndTime, string RoomName);
