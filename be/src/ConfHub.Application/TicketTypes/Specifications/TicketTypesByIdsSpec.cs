using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.TicketTypes.Specifications;

public sealed class TicketTypesByIdsSpec : Specification<TicketType>
{
    public TicketTypesByIdsSpec(List<Guid> ticketTypeIds)
    {
        Query.Where(ticketType => ticketTypeIds.Contains(ticketType.Id));
    }
}
