namespace ConfHub.Application.Registrations;

public sealed record MyRegistrationListItemResponse(
    Guid ConferenceId,
    string NameVi,
    string NameEn,
    string Venue,
    DateOnly FirstDate,
    DateOnly LastDate,
    string ConferenceStatus,
    string Status,
    MyTicketTypeResponse TicketType,
    int? WaitlistPosition);
