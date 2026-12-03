namespace ConfHub.Application.TicketTypes.UpdateTicketType;

// PromotedCount: số người trong danh sách chờ vừa được xếp chỗ vì số vé tăng (BR51).
public sealed record TicketTypeUpdateResponse(int PromotedCount);
