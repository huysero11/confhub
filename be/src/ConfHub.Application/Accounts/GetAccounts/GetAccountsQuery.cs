using MediatR;

namespace ConfHub.Application.Accounts.GetAccounts;

// Status, Role null = không lọc theo điều kiện đó.
public sealed record GetAccountsQuery(string? Status, string? Role, string? Q, int Page) : IRequest<AccountPageResponse>;
