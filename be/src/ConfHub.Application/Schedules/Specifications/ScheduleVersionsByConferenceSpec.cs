using Ardalis.Specification;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules.Specifications;

public sealed class ScheduleVersionsByConferenceSpec : Specification<ScheduleVersion>
{
    public ScheduleVersionsByConferenceSpec(Guid conferenceId)
    {
        Query.Where(version => version.ConferenceId == conferenceId);
    }
}
