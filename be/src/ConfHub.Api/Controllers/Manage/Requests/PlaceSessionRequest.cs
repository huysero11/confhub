namespace ConfHub.Api.Controllers.Manage.Requests;

// StartTime dạng "HH:mm" (TimeOnlyHourMinuteJsonConverter).
public sealed record PlaceSessionRequest(Guid DayId, TimeOnly StartTime, Guid RoomId);
