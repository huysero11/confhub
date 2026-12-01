using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.TicketTypes.Specifications;

public sealed class TicketTypesByConferenceSpec : Specification<TicketType, TicketTypeResponse>
{
    public TicketTypesByConferenceSpec(Guid conferenceId)
    {
        Query.Where(ticketType => ticketType.ConferenceId == conferenceId);
        Query.OrderBy(ticketType => ticketType.CreatedAt).ThenBy(ticketType => ticketType.Id);
        Query.Select(ticketType => new TicketTypeResponse(
            ticketType.Id,
            ticketType.NameVi,
            ticketType.NameEn,
            ticketType.Price,
            ticketType.Quota,
            ticketType.HeldCount,
            0,
            0));
    }
}
