namespace ConfHub.Application.Equipment;

// QuantityPerRoom: số phòng nào cũng có sẵn, diễn giả chỉ xin phần cần thêm.
public sealed record RentalItemResponse(Guid Id, string NameVi, string NameEn, int QuantityPerRoom);
