using Ardalis.Specification;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules.Specifications;

public sealed class ScheduleVersionsUsingDaySpec : Specification<ScheduleVersion>
{
    public ScheduleVersionsUsingDaySpec(Guid conferenceDayId)
    {
        Query.Where(version => version.Items.Any(item => item.ConferenceDayId == conferenceDayId));
        Query.Include(version => version.Items);
    }
}
