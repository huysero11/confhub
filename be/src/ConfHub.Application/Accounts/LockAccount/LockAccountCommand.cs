using MediatR;

namespace ConfHub.Application.Accounts.LockAccount;

public sealed record LockAccountCommand(Guid UserId) : IRequest;
