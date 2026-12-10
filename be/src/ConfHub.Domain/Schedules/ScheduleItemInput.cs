namespace ConfHub.Domain.Schedules;

// Vị trí một phiên do thuật toán trả về: đủ ngày + giờ + phòng là đã xếp, còn lại là chưa xếp kèm lý do.
// IsLocked: phiên ghim (chỉ có nghĩa khi đã xếp) — bản xếp lại giữ ghim của bản gốc (BR79).
public sealed record ScheduleItemInput(
    Guid SessionId,
    Guid? ConferenceDayId,
    TimeOnly? StartTime,
    Guid? RoomId,
    string? UnplacedReason,
    bool IsLocked = false);
