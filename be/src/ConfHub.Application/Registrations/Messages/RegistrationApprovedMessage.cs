namespace ConfHub.Application.Registrations.Messages;

// Sự kiện nghiệp vụ nhiều bên nghe (PROJECT.md mục 8): G4 gửi email; G6 thêm consumer tạo voucher.
// Chỉ mang Id — consumer đọc lại dữ liệu mới nhất.
public sealed record RegistrationApprovedMessage(Guid RegistrationId);
