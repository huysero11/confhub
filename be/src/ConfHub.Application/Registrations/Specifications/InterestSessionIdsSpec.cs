using Ardalis.Specification;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations.Specifications;

// Mỗi dấu quan tâm của hội nghị cho ra một SessionId (một phiên xuất hiện bao nhiêu lần = bấy nhiêu người).
public sealed class InterestSessionIdsSpec : Specification<Registration, Guid>
{
    public InterestSessionIdsSpec(Guid conferenceId)
    {
        Query.Where(registration => registration.ConferenceId == conferenceId);
        Query.SelectMany(registration => registration.SessionInterests.Select(sessionInterest => sessionInterest.SessionId));
    }
}
