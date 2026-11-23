namespace ConfHub.Application.Speakers;

public sealed record AvailabilityResponse(
    bool Declared,
    List<AvailabilityDayResponse> Days,
    List<string> Warnings);
