namespace ConfHub.Application.Common.Email;

public sealed record RegistrationApprovedEmail(
    string Email,
    string FullName,
    Guid ConferenceId,
    string ConferenceNameVi,
    string ConferenceNameEn,
    string Venue,
    DateOnly FirstDate,
    DateOnly LastDate,
    string TicketTypeNameVi,
    string TicketTypeNameEn);
