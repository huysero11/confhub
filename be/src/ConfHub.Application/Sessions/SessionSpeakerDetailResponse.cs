namespace ConfHub.Application.Sessions;

public sealed record SessionSpeakerDetailResponse(
    Guid SpeakerId,
    string FullName,
    string Email,
    string? Organization,
    string InvitationStatus);
