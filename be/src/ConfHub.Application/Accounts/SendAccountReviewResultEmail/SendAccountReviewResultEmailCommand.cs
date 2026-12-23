using MediatR;

namespace ConfHub.Application.Accounts.SendAccountReviewResultEmail;

public sealed record SendAccountReviewResultEmailCommand(Guid UserId, bool IsApproved, string? Reason) : IRequest;
