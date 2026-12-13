namespace ConfHub.Application.Registrations;

public sealed record MyRegistrationResponse(
    Guid ConferenceId,
    string NameVi,
    string NameEn,
    string Venue,
    DateOnly FirstDate,
    DateOnly LastDate,
    string ConferenceStatus,
    string Status,
    MyTicketTypeResponse TicketType,
    int? WaitlistPosition,
    string DietType,
    List<string> Allergies,
    List<Guid> InterestSessionIds,
    bool CanEdit,
    bool CanEditInterests,
    DateTime RegisteredAt);
