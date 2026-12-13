using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.PublicConferences;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Application.Speakers;
using ConfHub.Application.Speakers.Specifications;
using ConfHub.Application.Tracks.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using ConfHub.Domain.Speakers;
using MediatR;

namespace ConfHub.Application.Speaking.GetMyInvitations;

public sealed class GetMyInvitationsQueryHandler(
    ICurrentUser currentUser,
    IReadRepository<Session> sessionRepository,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Track> trackRepository,
    IReadRepository<User> userRepository,
    IReadRepository<SpeakerAvailability> availabilityRepository,
    PublicProgramLoader programLoader,
    VenueClock venueClock)
    : IRequestHandler<GetMyInvitationsQuery, List<MyConferenceInvitationsResponse>>
{
    public async Task<List<MyConferenceInvitationsResponse>> Handle(
        GetMyInvitationsQuery request,
        CancellationToken cancellationToken)
    {
        var speakerId = currentUser.UserId;
        var sessions = await sessionRepository.ListAsync(new SessionsBySpeakerSpec(speakerId), cancellationToken);
        if (sessions.Count == 0)
        {
            return [];
        }

        var conferenceIds = new List<Guid>();
        foreach (var session in sessions)
        {
            if (!conferenceIds.Contains(session.ConferenceId))
            {
                conferenceIds.Add(session.ConferenceId);
            }
        }

        var conferences = await conferenceRepository.ListAsync(new ConferencesWithDaysByIdsSpec(conferenceIds), cancellationToken);
        var tracks = await trackRepository.ListAsync(new TracksByConferencesSpec(conferenceIds), cancellationToken);
        var profiles = await SpeakerProfileLoader.LoadForSessionsAsync(userRepository, sessions, cancellationToken);
        var declaredDayIds = await LoadDeclaredDayIdsAsync(conferences, speakerId, cancellationToken);

        var response = new List<MyConferenceInvitationsResponse>();
        foreach (var conference in conferences.OrderBy(conference => conference.Days.Min(day => day.Date)))
        {
            // BR85: hội nghị đã công bố thì mỗi phiên kèm ngày, giờ, phòng (chương trình công khai, có cache).
            PublicProgram? program = null;
            if (PublicProgramLoader.IsScheduledStatus(conference.GetStatus(venueClock.UtcNow)))
            {
                program = await programLoader.LoadAsync(conference, cancellationToken);
            }

            var invitations = new List<MyInvitationResponse>();
            var canDeclareAvailability = false;
            foreach (var session in sessions)
            {
                if (session.ConferenceId != conference.Id)
                {
                    continue;
                }

                var myInvitation = session.FindSessionSpeaker(speakerId)
                    ?? throw new InvalidOperationException("The session must contain the speaker.");
                if (myInvitation.InvitationStatus != InvitationStatus.Declined)
                {
                    canDeclareAvailability = true;
                }

                invitations.Add(new MyInvitationResponse(
                    session.Id,
                    session.TitleVi,
                    session.TitleEn,
                    session.DurationMinutes,
                    FindTrackBadge(tracks, conference.Id, session.TrackId),
                    myInvitation.InvitationStatus.ToString(),
                    BuildCoSpeakers(session, speakerId, profiles),
                    myInvitation.InvitationStatus == InvitationStatus.Declined ? null : FindPlacement(program, session.Id)));
            }

            var availabilityDeclared = false;
            foreach (var day in conference.Days)
            {
                if (declaredDayIds.Contains(day.Id))
                {
                    availabilityDeclared = true;
                }
            }

            response.Add(new MyConferenceInvitationsResponse(
                conference.Id,
                conference.NameVi,
                conference.NameEn,
                conference.Venue,
                conference.Days.Min(day => day.Date),
                conference.Days.Max(day => day.Date),
                canDeclareAvailability,
                availabilityDeclared,
                program?.IsScheduled == true,
                invitations));
        }

        return response;
    }

    // Helper của Handle (cùng lớp): Màu track = thứ tự tạo của track trong hội nghị (tracks đã sắp theo thời điểm tạo).
    private static TrackBadgeResponse? FindTrackBadge(List<Track> tracks, Guid conferenceId, Guid? trackId)
    {
        if (trackId is null)
        {
            return null;
        }

        var colorIndex = 0;
        foreach (var track in tracks)
        {
            if (track.ConferenceId != conferenceId)
            {
                continue;
            }

            if (track.Id == trackId)
            {
                return new TrackBadgeResponse(track.NameVi, track.NameEn, colorIndex);
            }

            colorIndex++;
        }

        return null;
    }

    // Helper của Handle (cùng lớp): vị trí của phiên trong chương trình đã công bố, kèm ngày (theo Id ngày).
    private static MySessionPlacementResponse? FindPlacement(PublicProgram? program, Guid sessionId)
    {
        if (program is null)
        {
            return null;
        }

        foreach (var session in program.Sessions)
        {
            if (session.Id != sessionId || session.Placement is null)
            {
                continue;
            }

            foreach (var day in program.Days)
            {
                if (day.Id == session.Placement.DayId)
                {
                    return new MySessionPlacementResponse(
                        day.Date, session.Placement.StartTime, session.Placement.EndTime, session.Placement.RoomName);
                }
            }
        }

        return null;
    }

    private static List<CoSpeakerResponse> BuildCoSpeakers(
        Session session,
        Guid speakerId,
        Dictionary<Guid, SpeakerProfile> profiles)
    {
        var coSpeakers = new List<CoSpeakerResponse>();
        foreach (var sessionSpeaker in session.SessionSpeakers)
        {
            if (sessionSpeaker.SpeakerId != speakerId)
            {
                coSpeakers.Add(new CoSpeakerResponse(profiles[sessionSpeaker.SpeakerId].FullName, sessionSpeaker.InvitationStatus.ToString()));
            }
        }

        return coSpeakers;
    }

    private async Task<HashSet<Guid>> LoadDeclaredDayIdsAsync(
        List<Conference> conferences,
        Guid speakerId,
        CancellationToken cancellationToken)
    {
        var dayIds = new List<Guid>();
        foreach (var conference in conferences)
        {
            dayIds.AddRange(SpeakerAvailabilityService.GetDayIds(conference));
        }

        var declaredDayIds = new HashSet<Guid>();
        foreach (var availability in await availabilityRepository.ListAsync(new AvailabilitiesBySpeakerSpec(speakerId, dayIds), cancellationToken))
        {
            declaredDayIds.Add(availability.ConferenceDayId);
        }

        return declaredDayIds;
    }
}
