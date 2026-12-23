using Ardalis.Specification;
using ConfHub.Domain.Accounts;

namespace ConfHub.Application.Accounts.Specifications;

public sealed class AccountPageSpec : Specification<User, AccountRow>
{
    public const int PageSize = 20;

    // searchText tìm trong họ tên, email và đơn vị.
    public AccountPageSpec(UserStatus? status, string? roleCode, string? searchText, int page)
    {
        if (status is not null)
        {
            Query.Where(user => user.Status == status);
        }

        if (roleCode is not null)
        {
            Query.Where(user => user.Role.Code == roleCode);
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var term = searchText.Trim();
            Query.Where(user => user.FullName.Contains(term)
                || user.Email.Contains(term)
                || (user.Organization != null && user.Organization.Contains(term)));
        }

        // Mới nhất lên đầu; thêm Id để thứ tự luôn cố định khi hai tài khoản tạo cùng lúc.
        Query.OrderByDescending(user => user.CreatedAt).ThenBy(user => user.Id);
        Query.Skip((page - 1) * PageSize).Take(PageSize);
        Query.Select(user => new AccountRow(
            user.Id,
            user.FullName,
            user.Email,
            user.Role.Code,
            user.Organization,
            user.Status,
            user.CreatedAt));
    }
}
