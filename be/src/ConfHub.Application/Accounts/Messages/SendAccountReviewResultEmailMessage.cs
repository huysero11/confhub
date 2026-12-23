namespace ConfHub.Application.Accounts.Messages;

// Reason chỉ có khi bị từ chối.
public sealed record SendAccountReviewResultEmailMessage(Guid UserId, bool IsApproved, string? Reason);
