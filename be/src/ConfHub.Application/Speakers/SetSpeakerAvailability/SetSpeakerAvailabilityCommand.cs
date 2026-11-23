using MediatR;

namespace ConfHub.Application.Speakers.SetSpeakerAvailability;

public sealed record SetSpeakerAvailabilityCommand(
    Guid ConferenceId,
    Guid SpeakerId,
    List<DayAvailabilityInput> Days) : IRequest<AvailabilityResponse>;
