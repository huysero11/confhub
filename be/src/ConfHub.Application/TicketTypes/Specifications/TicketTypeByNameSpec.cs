using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.TicketTypes.Specifications;

public sealed class TicketTypeByNameSpec : Specification<TicketType>
{
    public TicketTypeByNameSpec(Guid conferenceId, string nameVi)
    {
        Query.Where(ticketType => ticketType.ConferenceId == conferenceId && ticketType.NameVi == nameVi);
    }
}
