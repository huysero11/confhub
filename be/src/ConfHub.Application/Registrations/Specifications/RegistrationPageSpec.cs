using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

public sealed class RegistrationPageSpec : Specification<Registration, RegistrationRow>
{
    public const int PageSize = 20;

    // status null = mọi trạng thái; searchText tìm trong họ tên và email (qua navigation User).
    public RegistrationPageSpec(
        Guid conferenceId,
        RegistrationStatus? status,
        Guid? ticketTypeId,
        string? searchText,
        int page)
    {
        Query.Where(registration => registration.ConferenceId == conferenceId);

        if (status is not null)
        {
            Query.Where(registration => registration.Status == status);
        }

        if (ticketTypeId is not null)
        {
            Query.Where(registration => registration.TicketTypeId == ticketTypeId);
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var term = searchText.Trim();
            Query.Where(registration => registration.User.FullName.Contains(term)
                || registration.User.Email.Contains(term));
        }

        Query.OrderBy(registration => registration.CreatedAt).ThenBy(registration => registration.Id);
        Query.Skip((page - 1) * PageSize).Take(PageSize);
        Query.Select(registration => new RegistrationRow(
            registration.Id,
            registration.User.FullName,
            registration.User.Email,
            registration.User.Organization,
            registration.TicketTypeId,
            registration.Status,
            registration.DietType,
            registration.Allergies,
            registration.SessionInterests.Count,
            registration.CreatedAt));
    }
}
