using Ardalis.Specification;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules.Specifications;

public sealed class ScheduleVersionsUsingRoomSpec : Specification<ScheduleVersion>
{
    public ScheduleVersionsUsingRoomSpec(Guid roomId)
    {
        Query.Where(version => version.Items.Any(item => item.RoomId == roomId));
        Query.Include(version => version.Items);
    }
}
