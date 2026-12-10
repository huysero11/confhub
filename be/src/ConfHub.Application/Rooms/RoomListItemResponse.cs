namespace ConfHub.Application.Rooms;

// PublishedSessionCount: số phiên của bản lịch đang công bố đặt ở phòng này — hộp xác nhận xóa phòng nêu ra (BR78).
public sealed record RoomListItemResponse(Guid Id, string Name, int Capacity, int PublishedSessionCount);
