namespace ConfHub.Application.Speaking;

public sealed record MyInvitationResponse(
    Guid SessionId,
    string TitleVi,
    string TitleEn,
    int DurationMinutes,
    TrackBadgeResponse? Track,
    string MyStatus,
    List<CoSpeakerResponse> CoSpeakers,
    MySessionPlacementResponse? Placement);
