using MediatR;

namespace ConfHub.Application.Accounts.RejectAccount;

public sealed record RejectAccountCommand(Guid UserId, string Reason) : IRequest;
