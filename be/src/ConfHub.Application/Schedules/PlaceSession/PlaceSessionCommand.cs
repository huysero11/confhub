using MediatR;

namespace ConfHub.Application.Schedules.PlaceSession;

public sealed record PlaceSessionCommand(
    Guid ConferenceId,
    Guid VersionId,
    Guid SessionId,
    Guid DayId,
    TimeOnly StartTime,
    Guid RoomId) : IRequest<ScheduleVersionDetailResponse>;
