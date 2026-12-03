using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

// Cùng thứ tự với WaitlistedRegistrationsSpec — vị trí hiện ra phải khớp thứ tự đôn thật.
public sealed class WaitlistEntriesSpec : Specification<Registration, WaitlistEntry>
{
    public WaitlistEntriesSpec(List<Guid> ticketTypeIds)
    {
        Query.Where(registration => ticketTypeIds.Contains(registration.TicketTypeId)
            && registration.Status == RegistrationStatus.Waitlisted);
        Query.OrderBy(registration => registration.CreatedAt).ThenBy(registration => registration.Id);
        Query.Select(registration => new WaitlistEntry(registration.Id, registration.TicketTypeId));
    }
}
