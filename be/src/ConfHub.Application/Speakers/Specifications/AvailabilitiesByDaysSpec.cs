using Ardalis.Specification;
using ConfHub.Domain.Speakers;

namespace ConfHub.Application.Speakers.Specifications;

public sealed class AvailabilitiesByDaysSpec : Specification<SpeakerAvailability>
{
    public AvailabilitiesByDaysSpec(List<Guid> dayIds)
    {
        Query.Where(availability => dayIds.Contains(availability.ConferenceDayId));
    }
}
