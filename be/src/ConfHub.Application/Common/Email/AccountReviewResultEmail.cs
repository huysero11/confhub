namespace ConfHub.Application.Common.Email;

public sealed record AccountReviewResultEmail(string Email, string FullName, bool IsApproved, string? Reason);
