using MediatR;

namespace ConfHub.Application.Accounts.UnlockAccount;

public sealed record UnlockAccountCommand(Guid UserId) : IRequest;
