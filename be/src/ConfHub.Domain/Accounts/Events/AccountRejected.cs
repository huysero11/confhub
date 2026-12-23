using ConfHub.Domain.Common;

namespace ConfHub.Domain.Accounts.Events;

// Lý do chỉ đi qua sự kiện rồi vào email, không lưu ở bảng Users (BR86).
public sealed record AccountRejected(Guid UserId, string Reason) : IDomainEvent;
