namespace ConfHub.Application.Accounts;

public sealed record AccountListItemResponse(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    string? Organization,
    string Status,
    DateTime CreatedAt);
