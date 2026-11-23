namespace ConfHub.Api.Controllers.Manage.Requests;

public sealed record SessionRequest(
    string TitleVi,
    string TitleEn,
    string? AbstractVi,
    string? AbstractEn,
    Guid? TrackId,
    int DurationMinutes,
    int? ExpectedSize);
