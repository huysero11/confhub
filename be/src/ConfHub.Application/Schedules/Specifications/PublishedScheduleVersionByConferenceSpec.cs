using Ardalis.Specification;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules.Specifications;

public sealed class PublishedScheduleVersionByConferenceSpec : Specification<ScheduleVersion>
{
    public PublishedScheduleVersionByConferenceSpec(Guid conferenceId)
    {
        Query.Where(version => version.ConferenceId == conferenceId && version.Status == ScheduleVersionStatus.Published);
        Query.Include(version => version.Items);
    }
}
