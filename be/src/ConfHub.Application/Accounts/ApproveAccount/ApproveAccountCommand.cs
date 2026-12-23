using MediatR;

namespace ConfHub.Application.Accounts.ApproveAccount;

public sealed record ApproveAccountCommand(Guid UserId) : IRequest;
