using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations;
using ConfHub.Application.Rooms.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Application.Speakers;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Sessions.GetSessions;

public sealed class GetSessionsQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<Session> sessionRepository,
    IReadRepository<Room> roomRepository,
    IReadRepository<User> userRepository,
    IReadRepository<Registration> registrationRepository) : IRequestHandler<GetSessionsQuery, List<SessionListItemResponse>>
{
    public async Task<List<SessionListItemResponse>> Handle(GetSessionsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var sessions = await sessionRepository.ListAsync(new SessionsByConferenceSpec(conference.Id), cancellationToken);
        var profiles = await SpeakerProfileLoader.LoadForSessionsAsync(userRepository, sessions, cancellationToken);

        // Danh sách phòng đã sắp sức chứa giảm dần → phần tử đầu là phòng lớn nhất.
        var rooms = await roomRepository.ListAsync(new RoomsByConferenceSpec(conference.Id), cancellationToken);
        int? largestRoomCapacity = rooms.Count > 0 ? rooms[0].Capacity : null;
        var longestFreeMinutes = conference.LongestFreeMinutes();
        var interestCounts = await RegistrationCounts.LoadInterestsBySessionAsync(registrationRepository, conference.Id, cancellationToken);

        var response = new List<SessionListItemResponse>();
        foreach (var session in sessions)
        {
            var speakers = new List<SessionSpeakerResponse>();
            foreach (var sessionSpeaker in session.SessionSpeakers)
            {
                var profile = profiles[sessionSpeaker.SpeakerId];
                speakers.Add(new SessionSpeakerResponse(sessionSpeaker.SpeakerId, profile.FullName, sessionSpeaker.InvitationStatus.ToString()));
            }

            var warnings = SessionWarnings.Compute(
                session.DurationMinutes,
                session.ExpectedSize,
                session.HasAcceptedSpeaker,
                largestRoomCapacity,
                longestFreeMinutes);
            interestCounts.TryGetValue(session.Id, out var interestCount);
            response.Add(new SessionListItemResponse(
                session.Id,
                session.TitleVi,
                session.TitleEn,
                session.TrackId,
                session.DurationMinutes,
                session.ExpectedSize,
                speakers,
                warnings,
                interestCount));
        }

        return response;
    }
}
