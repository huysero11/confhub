using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

public sealed class RegistrationsByTicketTypeSpec : Specification<Registration>
{
    public RegistrationsByTicketTypeSpec(Guid ticketTypeId)
    {
        Query.Where(registration => registration.TicketTypeId == ticketTypeId);
    }
}
