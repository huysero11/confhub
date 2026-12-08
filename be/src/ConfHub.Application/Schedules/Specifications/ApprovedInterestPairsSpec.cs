using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Schedules.Specifications;

// Ma trận W chỉ dùng quan tâm của đăng ký Approved (BR56); chỉ đọc 2 cột, không tải cả đăng ký.
public sealed class ApprovedInterestPairsSpec : Specification<Registration, InterestPair>
{
    public ApprovedInterestPairsSpec(Guid conferenceId)
    {
        Query.Where(registration => registration.ConferenceId == conferenceId
            && registration.Status == RegistrationStatus.Approved);
        Query.SelectMany(registration => registration.SessionInterests
            .Select(sessionInterest => new InterestPair(registration.Id, sessionInterest.SessionId)));
    }
}
