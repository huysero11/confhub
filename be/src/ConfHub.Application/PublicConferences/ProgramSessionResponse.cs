namespace ConfHub.Application.PublicConferences;

public sealed record ProgramSessionResponse(
    Guid Id,
    string TitleVi,
    string TitleEn,
    Guid? TrackId,
    int DurationMinutes,
    List<ProgramSpeakerResponse> Speakers,
    ProgramPlacementResponse? Placement);
