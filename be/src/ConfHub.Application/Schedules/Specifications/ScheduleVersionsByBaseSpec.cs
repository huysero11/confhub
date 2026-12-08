using Ardalis.Specification;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules.Specifications;

public sealed class ScheduleVersionsByBaseSpec : Specification<ScheduleVersion>
{
    public ScheduleVersionsByBaseSpec(Guid baseVersionId)
    {
        Query.Where(version => version.BaseVersionId == baseVersionId);
    }
}
