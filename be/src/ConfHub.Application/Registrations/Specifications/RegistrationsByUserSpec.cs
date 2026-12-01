using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

public sealed class RegistrationsByUserSpec : Specification<Registration>
{
    public RegistrationsByUserSpec(Guid userId)
    {
        Query.Where(registration => registration.UserId == userId);
    }
}
