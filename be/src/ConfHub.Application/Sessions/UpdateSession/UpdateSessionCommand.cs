using MediatR;

namespace ConfHub.Application.Sessions.UpdateSession;

public sealed record UpdateSessionCommand(
    Guid ConferenceId,
    Guid SessionId,
    string TitleVi,
    string TitleEn,
    string? AbstractVi,
    string? AbstractEn,
    Guid? TrackId,
    int DurationMinutes,
    int? ExpectedSize) : IRequest;
