using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

// Hàng chờ của một loại vé, người đăng ký sớm nhất đứng đầu (BR51).
public sealed class WaitlistedRegistrationsSpec : Specification<Registration>
{
    public WaitlistedRegistrationsSpec(Guid ticketTypeId)
    {
        Query.Where(registration => registration.TicketTypeId == ticketTypeId
            && registration.Status == RegistrationStatus.Waitlisted);
        Query.OrderBy(registration => registration.CreatedAt).ThenBy(registration => registration.Id);
    }
}
