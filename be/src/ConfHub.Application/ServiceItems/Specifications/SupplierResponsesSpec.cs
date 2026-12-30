using Ardalis.Specification;
using ConfHub.Domain.Accounts;

namespace ConfHub.Application.ServiceItems.Specifications;

public sealed class SupplierResponsesSpec : Specification<User, SupplierResponse>
{
    public SupplierResponsesSpec()
    {
        Query.Where(user => user.Status == UserStatus.Active && user.Role.Code == RoleCodes.Supplier);
        Query.OrderBy(user => user.Organization).ThenBy(user => user.FullName);
        Query.Select(user => new SupplierResponse(user.Id, user.FullName, user.Organization, user.Email));
    }
}
