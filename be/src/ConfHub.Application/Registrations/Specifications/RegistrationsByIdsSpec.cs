using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

// Lọc theo cả hội nghị: Id của hội nghị khác không bao giờ bị đổi (bị tính là "bỏ qua").
public sealed class RegistrationsByIdsSpec : Specification<Registration>
{
    public RegistrationsByIdsSpec(Guid conferenceId, List<Guid> registrationIds)
    {
        Query.Where(registration => registration.ConferenceId == conferenceId
            && registrationIds.Contains(registration.Id));
        Query.Include(registration => registration.SessionInterests);
        Query.Include(registration => registration.Vouchers);

        // Hai danh sách con trong một câu JOIN sẽ nhân số dòng lên (10 phiên × 4 suất = 40 dòng) → tách câu truy vấn.
        Query.AsSplitQuery();
    }
}
