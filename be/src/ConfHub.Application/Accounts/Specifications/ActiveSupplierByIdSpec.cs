using Ardalis.Specification;
using ConfHub.Domain.Accounts;

namespace ConfHub.Application.Accounts.Specifications;

public sealed class ActiveSupplierByIdSpec : Specification<User>
{
    public ActiveSupplierByIdSpec(Guid userId)
    {
        Query.Where(user => user.Id == userId
            && user.Status == UserStatus.Active
            && user.Role.Code == RoleCodes.Supplier);
    }
}
