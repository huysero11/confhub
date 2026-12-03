using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

// Chỉ 3 cột nhỏ của mọi đăng ký trong hội nghị, đủ để đếm theo trạng thái và tổng hợp suất ăn.
public sealed class RegistrationSummaryRowsSpec : Specification<Registration, RegistrationSummaryRow>
{
    public RegistrationSummaryRowsSpec(Guid conferenceId)
    {
        Query.Where(registration => registration.ConferenceId == conferenceId);
        Query.Select(registration => new RegistrationSummaryRow(
            registration.Status,
            registration.DietType,
            registration.Allergies));
    }
}
