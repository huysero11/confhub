namespace ConfHub.Domain.Schedules;

// Vị trí một phiên do thuật toán trả về: đủ ngày + giờ + phòng là đã xếp, còn lại là chưa xếp kèm lý do.
public sealed record ScheduleItemInput(
    Guid SessionId,
    Guid? ConferenceDayId,
    TimeOnly? StartTime,
    Guid? RoomId,
    string? UnplacedReason);
