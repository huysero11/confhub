using MediatR;

namespace ConfHub.Application.Speakers.GetSpeakerAvailability;

public sealed record GetSpeakerAvailabilityQuery(Guid ConferenceId, Guid SpeakerId) : IRequest<AvailabilityResponse>;
