using ConfHub.Application.Accounts.Specifications;
using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Accounts;
using MediatR;

namespace ConfHub.Application.Accounts.GetAccounts;

public sealed class GetAccountsQueryHandler(IReadRepository<User> userRepository)
    : IRequestHandler<GetAccountsQuery, AccountPageResponse>
{
    public async Task<AccountPageResponse> Handle(GetAccountsQuery request, CancellationToken cancellationToken)
    {
        UserStatus? status = null;
        if (request.Status is not null)
        {
            status = Enum.Parse<UserStatus>(request.Status);
        }

        var spec = new AccountPageSpec(status, request.Role, request.Q, request.Page);
        var rows = await userRepository.ListAsync(spec, cancellationToken);
        var total = await userRepository.CountAsync(spec, cancellationToken);

        // Số chờ duyệt không phụ thuộc bộ lọc: hiện ở tab và ở sidebar.
        var pendingCount = await userRepository.CountAsync(new UsersByStatusSpec(UserStatus.PendingApproval), cancellationToken);

        var items = new List<AccountListItemResponse>();
        foreach (var row in rows)
        {
            items.Add(new AccountListItemResponse(
                row.Id,
                row.FullName,
                row.Email,
                row.Role,
                row.Organization,
                row.Status.ToString(),
                row.CreatedAt));
        }

        return new AccountPageResponse(items, request.Page, AccountPageSpec.PageSize, total, pendingCount);
    }
}
