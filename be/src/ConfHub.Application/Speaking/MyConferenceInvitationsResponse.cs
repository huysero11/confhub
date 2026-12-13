namespace ConfHub.Application.Speaking;

public sealed record MyConferenceInvitationsResponse(
    Guid ConferenceId,
    string NameVi,
    string NameEn,
    string Venue,
    DateOnly FirstDate,
    DateOnly LastDate,
    bool CanDeclareAvailability,
    bool AvailabilityDeclared,
    bool IsScheduled,
    List<MyInvitationResponse> Sessions);
