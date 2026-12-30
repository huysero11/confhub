namespace ConfHub.Application.Conferences;

public sealed record ConferenceListItemResponse(
    Guid Id,
    string NameVi,
    string NameEn,
    string Venue,
    string Status,
    DateTime RegistrationCloseAt,
    DateOnly FirstDate,
    DateOnly LastDate,
    int RoomCount,
    int SessionCount,
    int InvitedSpeakerCount,
    int AcceptedSpeakerCount,
    int PendingRegistrationCount,
    int PendingEquipmentRequestCount);
