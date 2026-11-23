using ConfHub.Application.Common;
using MediatR;

namespace ConfHub.Application.Sessions.CreateSession;

public sealed record CreateSessionCommand(
    Guid ConferenceId,
    string TitleVi,
    string TitleEn,
    string? AbstractVi,
    string? AbstractEn,
    Guid? TrackId,
    int DurationMinutes,
    int? ExpectedSize) : IRequest<CreatedIdResponse>;
