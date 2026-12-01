namespace ConfHub.Application.Sessions;

public sealed record SessionListItemResponse(
    Guid Id,
    string TitleVi,
    string TitleEn,
    Guid? TrackId,
    int DurationMinutes,
    int? ExpectedSize,
    List<SessionSpeakerResponse> Speakers,
    List<string> Warnings,
    int InterestCount);
