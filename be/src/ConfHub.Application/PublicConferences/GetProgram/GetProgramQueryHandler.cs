using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Application.Tracks.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.PublicConferences.GetProgram;

public sealed class GetProgramQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Track> trackRepository,
    IReadRepository<Session> sessionRepository,
    IReadRepository<User> userRepository,
    IReadRepository<Registration> registrationRepository,
    ICurrentUser currentUser,
    VenueClock venueClock) : IRequestHandler<GetProgramQuery, ProgramResponse>
{
    public async Task<ProgramResponse> Handle(GetProgramQuery request, CancellationToken cancellationToken)
    {
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = PublicConferenceAccess.EnsurePublic(conference, request.ConferenceId);

        // Track đã sắp theo thời điểm tạo → vị trí trong danh sách là số màu (như G3).
        var tracks = await trackRepository.ListAsync(new TracksByConferenceSpec(conference.Id), cancellationToken);
        var programTracks = new List<ProgramTrackResponse>();
        for (var colorIndex = 0; colorIndex < tracks.Count; colorIndex++)
        {
            var track = tracks[colorIndex];
            programTracks.Add(new ProgramTrackResponse(track.Id, track.NameVi, track.NameEn, colorIndex));
        }

        var sessions = await sessionRepository.ListAsync(new SessionsByConferenceSpec(conference.Id), cancellationToken);
        var profiles = await PublicSpeakerLoader.LoadAcceptedAsync(userRepository, sessions, cancellationToken);

        var programSessions = new List<ProgramSessionResponse>();
        foreach (var session in sessions)
        {
            var speakers = new List<ProgramSpeakerResponse>();
            foreach (var sessionSpeaker in PublicSpeakerLoader.AcceptedSessionSpeakers(session))
            {
                if (profiles.TryGetValue(sessionSpeaker.SpeakerId, out var profile))
                {
                    speakers.Add(new ProgramSpeakerResponse(profile.FullName, profile.Organization));
                }
            }

            programSessions.Add(new ProgramSessionResponse(
                session.Id, session.TitleVi, session.TitleEn, session.TrackId, session.DurationMinutes, speakers));
        }

        // ---------- PHIÊN QUAN TÂM CỦA NGƯỜI XEM (có token, UC13) ----------
        List<Guid>? myInterestSessionIds = null;
        var canEditInterests = false;
        if (currentUser.TryGetUserId(out var userId))
        {
            var registration = await registrationRepository.FirstOrDefaultAsync(
                new RegistrationByUserSpec(conference.Id, userId), cancellationToken);
            if (registration is not null
                && registration.Status != RegistrationStatus.Rejected
                && registration.Status != RegistrationStatus.Cancelled)
            {
                myInterestSessionIds = [];
                foreach (var sessionInterest in registration.SessionInterests)
                {
                    myInterestSessionIds.Add(sessionInterest.SessionId);
                }

                canEditInterests = conference.IsAcceptingRegistrations(venueClock.UtcNow);
            }
        }

        return new ProgramResponse(programTracks, programSessions, myInterestSessionIds, canEditInterests);
    }
}
