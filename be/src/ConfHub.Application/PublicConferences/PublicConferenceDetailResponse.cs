namespace ConfHub.Application.PublicConferences;

public sealed record PublicConferenceDetailResponse(
    Guid Id,
    string NameVi,
    string NameEn,
    string? DescriptionVi,
    string? DescriptionEn,
    string Venue,
    string Status,
    DateTime RegistrationCloseAt,
    bool RequireApproval,
    List<PublicConferenceDayResponse> Days,
    List<PublicTicketTypeResponse> TicketTypes);
