using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

public sealed class TicketTypeStatusRowsSpec : Specification<Registration, TicketTypeStatusRow>
{
    public TicketTypeStatusRowsSpec(Guid conferenceId)
    {
        Query.Where(registration => registration.ConferenceId == conferenceId);
        Query.Select(registration => new TicketTypeStatusRow(registration.TicketTypeId, registration.Status));
    }
}
