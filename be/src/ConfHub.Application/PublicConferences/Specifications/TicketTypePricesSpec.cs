using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.PublicConferences.Specifications;

public sealed class TicketTypePricesSpec : Specification<TicketType, TicketTypePrice>
{
    public TicketTypePricesSpec(List<Guid> conferenceIds)
    {
        Query.Where(ticketType => conferenceIds.Contains(ticketType.ConferenceId));
        Query.Select(ticketType => new TicketTypePrice(ticketType.ConferenceId, ticketType.Price));
    }
}
