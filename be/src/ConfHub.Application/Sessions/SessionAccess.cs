using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using FluentValidation;
using FluentValidation.Results;

namespace ConfHub.Application.Sessions;

public static class SessionAccess
{
    // Phiên của hội nghị khác trả cùng 404 như phiên không tồn tại (BR16).
    public static Session EnsureInConference(Session? session, Guid conferenceId, Guid sessionId)
    {
        if (session is null || session.ConferenceId != conferenceId)
        {
            throw new NotFoundException(nameof(Session), sessionId);
        }

        return session;
    }

    // UC08 E5: track của hội nghị khác là lỗi dữ liệu nhập (400 Validation), không phải 404.
    public static async Task EnsureTrackInConferenceAsync(
        IReadRepository<Track> trackRepository,
        Guid conferenceId,
        Guid? trackId,
        CancellationToken cancellationToken)
    {
        if (trackId is null)
        {
            return;
        }

        var track = await trackRepository.GetByIdAsync(trackId.Value, cancellationToken);
        if (track is null || track.ConferenceId != conferenceId)
        {
            var failures = new List<ValidationFailure>
            {
                new("TrackId", "The track does not belong to this conference.")
                {
                    ErrorCode = ConferenceErrorCodes.TrackNotInConference
                }
            };
            throw new ValidationException(failures);
        }
    }
}
