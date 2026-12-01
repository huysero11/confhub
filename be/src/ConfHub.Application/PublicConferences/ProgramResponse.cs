namespace ConfHub.Application.PublicConferences;

public sealed record ProgramResponse(List<ProgramTrackResponse> Tracks, List<ProgramSessionResponse> Sessions);
