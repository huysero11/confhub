using ConfHub.Application.Speaking;

namespace ConfHub.Application.PublicConferences;

public sealed record PublicSessionResponse(
    Guid Id,
    string TitleVi,
    string TitleEn,
    string? AbstractVi,
    string? AbstractEn,
    TrackBadgeResponse? Track,
    int DurationMinutes,
    List<PublicSpeakerResponse> Speakers);
