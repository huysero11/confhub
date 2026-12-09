using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Schedules.Specifications;

// Người nhận email lịch phía người tham dự (BR75): chỉ đọc 2 cột.
public sealed class ApprovedAttendeesSpec : Specification<Registration, ApprovedAttendee>
{
    public ApprovedAttendeesSpec(Guid conferenceId)
    {
        Query.Where(registration => registration.ConferenceId == conferenceId
            && registration.Status == RegistrationStatus.Approved);
        Query.Select(registration => new ApprovedAttendee(registration.Id, registration.UserId));
    }
}
