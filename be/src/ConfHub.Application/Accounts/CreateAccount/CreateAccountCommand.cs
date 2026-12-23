using ConfHub.Application.Common;
using MediatR;

namespace ConfHub.Application.Accounts.CreateAccount;

public sealed record CreateAccountCommand(string FullName, string Email, string Role) : IRequest<CreatedIdResponse>;
