using ConfHub.Domain.Accounts;

namespace ConfHub.Application.Accounts;

// Đúng các cột màn Tài khoản cần: không đọc PasswordHash ra khỏi CSDL.
public sealed record AccountRow(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    string? Organization,
    UserStatus Status,
    DateTime CreatedAt);
