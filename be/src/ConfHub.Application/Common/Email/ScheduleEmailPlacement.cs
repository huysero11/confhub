namespace ConfHub.Application.Common.Email;

public sealed record ScheduleEmailPlacement(DateOnly Date, TimeOnly StartTime, TimeOnly EndTime, string RoomName);
