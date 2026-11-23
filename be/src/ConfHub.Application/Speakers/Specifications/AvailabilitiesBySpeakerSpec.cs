using Ardalis.Specification;
using ConfHub.Domain.Speakers;

namespace ConfHub.Application.Speakers.Specifications;

public sealed class AvailabilitiesBySpeakerSpec : Specification<SpeakerAvailability>
{
    public AvailabilitiesBySpeakerSpec(Guid speakerId, List<Guid> dayIds)
    {
        Query.Where(availability => availability.SpeakerId == speakerId && dayIds.Contains(availability.ConferenceDayId));
    }
}
