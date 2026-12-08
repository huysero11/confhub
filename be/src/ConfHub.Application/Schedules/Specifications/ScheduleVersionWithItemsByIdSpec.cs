using Ardalis.Specification;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules.Specifications;

public sealed class ScheduleVersionWithItemsByIdSpec : Specification<ScheduleVersion>
{
    public ScheduleVersionWithItemsByIdSpec(Guid versionId)
    {
        Query.Where(version => version.Id == versionId);
        Query.Include(version => version.Items);
    }
}
