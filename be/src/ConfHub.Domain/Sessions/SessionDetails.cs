namespace ConfHub.Domain.Sessions;

public sealed record SessionDetails(
    Guid? TrackId,
    string TitleVi,
    string TitleEn,
    string? AbstractVi,
    string? AbstractEn,
    int DurationMinutes,
    int? ExpectedSize);
