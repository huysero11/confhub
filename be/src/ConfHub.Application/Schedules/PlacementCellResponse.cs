namespace ConfHub.Application.Schedules;

// Một ô của lưới (ngày, giờ bắt đầu, phòng) mà phiên đặt vừa. Codes rỗng = hợp lệ (tô xanh); có mã = tô đỏ (BR71).
public sealed record PlacementCellResponse(Guid DayId, TimeOnly StartTime, Guid RoomId, List<string> Codes);
