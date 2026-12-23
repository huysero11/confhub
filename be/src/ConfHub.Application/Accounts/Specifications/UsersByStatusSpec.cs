using Ardalis.Specification;
using ConfHub.Domain.Accounts;

namespace ConfHub.Application.Accounts.Specifications;

public sealed class UsersByStatusSpec : Specification<User>
{
    public UsersByStatusSpec(UserStatus status)
    {
        Query.Where(user => user.Status == status);
    }
}
