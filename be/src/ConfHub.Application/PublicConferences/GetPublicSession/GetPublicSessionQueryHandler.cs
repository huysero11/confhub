using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Sessions;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Application.Speaking;
using ConfHub.Application.Tracks;
using ConfHub.Application.Tracks.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.PublicConferences.GetPublicSession;

public sealed class GetPublicSessionQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Session> sessionRepository,
    IReadRepository<Track> trackRepository,
    IReadRepository<User> userRepository) : IRequestHandler<GetPublicSessionQuery, PublicSessionResponse>
{
    public async Task<PublicSessionResponse> Handle(GetPublicSessionQuery request, CancellationToken cancellationToken)
    {
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = PublicConferenceAccess.EnsurePublic(conference, request.ConferenceId);

        var session = await sessionRepository.FirstOrDefaultAsync(
            new SessionWithSpeakersByIdSpec(request.SessionId), cancellationToken);
        session = SessionAccess.EnsureInConference(session, conference.Id, request.SessionId);

        var tracks = await trackRepository.ListAsync(new TracksByConferenceSpec(conference.Id), cancellationToken);
        var profiles = await PublicSpeakerLoader.LoadAcceptedAsync(userRepository, [session], cancellationToken);

        var speakers = new List<PublicSpeakerResponse>();
        foreach (var sessionSpeaker in PublicSpeakerLoader.AcceptedSessionSpeakers(session))
        {
            if (profiles.TryGetValue(sessionSpeaker.SpeakerId, out var profile))
            {
                speakers.Add(new PublicSpeakerResponse(profile.FullName, profile.Organization, profile.Bio));
            }
        }

        return new PublicSessionResponse(
            session.Id,
            session.TitleVi,
            session.TitleEn,
            session.AbstractVi,
            session.AbstractEn,
            FindTrackBadge(tracks, session.TrackId),
            session.DurationMinutes,
            speakers);
    }

    // Helper của Handle (cùng lớp): Track đã sắp theo thời điểm tạo → vị trí trong danh sách là số màu.
    private static TrackBadgeResponse? FindTrackBadge(List<TrackResponse> tracks, Guid? trackId)
    {
        for (var colorIndex = 0; colorIndex < tracks.Count; colorIndex++)
        {
            if (tracks[colorIndex].Id == trackId)
            {
                return new TrackBadgeResponse(tracks[colorIndex].NameVi, tracks[colorIndex].NameEn, colorIndex);
            }
        }

        return null;
    }
}
