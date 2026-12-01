namespace ConfHub.Application.PublicConferences;

public sealed record PublicConferenceListItemResponse(
    Guid Id,
    string NameVi,
    string NameEn,
    string Venue,
    DateOnly FirstDate,
    DateOnly LastDate,
    string Status,
    DateTime RegistrationCloseAt,
    int SessionCount,
    decimal? MinPrice);
