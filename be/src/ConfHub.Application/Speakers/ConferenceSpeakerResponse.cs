namespace ConfHub.Application.Speakers;

public sealed record ConferenceSpeakerResponse(
    Guid SpeakerId,
    string FullName,
    string Email,
    string? Organization,
    List<SpeakerSessionResponse> Sessions,
    AvailabilityResponse Availability);
