namespace ConfHub.Application.Accounts.Messages;

// Chỉ mang UserId: token đặt mật khẩu do consumer sinh, không nằm trong hàng đợi (BR07).
public sealed record SendAccountCreatedEmailMessage(Guid UserId);
