using Ardalis.Specification;
using ConfHub.Domain.Speakers;

namespace ConfHub.Application.Speakers.Specifications;

public sealed class AvailabilityDayIdsSpec : Specification<SpeakerAvailability, Guid>
{
    public AvailabilityDayIdsSpec(List<Guid> dayIds)
    {
        Query.Where(availability => dayIds.Contains(availability.ConferenceDayId));
        Query.Select(availability => availability.ConferenceDayId);
    }
}
