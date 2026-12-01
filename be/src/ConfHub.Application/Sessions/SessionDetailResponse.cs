namespace ConfHub.Application.Sessions;

public sealed record SessionDetailResponse(
    Guid Id,
    string TitleVi,
    string TitleEn,
    string? AbstractVi,
    string? AbstractEn,
    Guid? TrackId,
    int DurationMinutes,
    int? ExpectedSize,
    List<SessionSpeakerDetailResponse> Speakers,
    int InterestCount);
