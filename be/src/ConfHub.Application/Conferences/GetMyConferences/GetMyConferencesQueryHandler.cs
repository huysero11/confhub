using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Rooms.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Conferences.GetMyConferences;

public sealed class GetMyConferencesQueryHandler(
    ICurrentUser currentUser,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Room> roomRepository,
    IReadRepository<Session> sessionRepository,
    VenueClock venueClock) : IRequestHandler<GetMyConferencesQuery, List<ConferenceListItemResponse>>
{
    public async Task<List<ConferenceListItemResponse>> Handle(GetMyConferencesQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conferences = await conferenceRepository.ListAsync(new ConferencesByOwnerSpec(userId), cancellationToken);

        // Với mỗi conference cần đếm số phòng: đếm các phòng có room.ConferenceId = conference.Id
        // conferenceIds: id các conference của người này, VD {A, B, C}
        var conferenceIds = new List<Guid>();
        foreach (var conference in conferences)
        {
            conferenceIds.Add(conference.Id);
        }

        // Mỗi phòng cho ra ConferenceId của nó, VD {A, A, A, B}: A có 3 phòng, B có 1 phòng, C không có phòng
        var roomConferenceIds = await roomRepository.ListAsync(new RoomConferenceIdsSpec(conferenceIds), cancellationToken);

        var roomCounts = new Dictionary<Guid, int>();
        foreach (var conferenceId in roomConferenceIds)
        {
            roomCounts.TryGetValue(conferenceId, out var count);
            roomCounts[conferenceId] = count + 1;
        }

        var sessions = await sessionRepository.ListAsync(new SessionsByConferencesSpec(conferenceIds), cancellationToken);

        var nowUtc = venueClock.UtcNow;
        for (var i = 0; i < conferences.Count; i++)
        {
            roomCounts.TryGetValue(conferences[i].Id, out var roomCount);

            // BR42: hội nghị đang mở mà đã qua hạn hiện là đã đóng.
            var status = Conference.EffectiveStatus(
                Enum.Parse<ConferenceStatus>(conferences[i].Status), conferences[i].RegistrationCloseAt, nowUtc);

            conferences[i] = CountSessionsAndSpeakers(
                conferences[i] with { RoomCount = roomCount, Status = status.ToString() },
                sessions);
        }

        return conferences;
    }

    // Helper của Handle (cùng lớp): Một người ở nhiều phiên chỉ đếm 1 lần (thẻ hội nghị "4/5 DG nhận lời").
    private static ConferenceListItemResponse CountSessionsAndSpeakers(
        ConferenceListItemResponse conference,
        List<Session> sessions)
    {
        var sessionCount = 0;
        var invitedSpeakerIds = new HashSet<Guid>();
        var acceptedSpeakerIds = new HashSet<Guid>();
        foreach (var session in sessions)
        {
            if (session.ConferenceId != conference.Id)
            {
                continue;
            }

            sessionCount++;
            foreach (var sessionSpeaker in session.SessionSpeakers)
            {
                invitedSpeakerIds.Add(sessionSpeaker.SpeakerId);
                if (sessionSpeaker.InvitationStatus == InvitationStatus.Accepted)
                {
                    acceptedSpeakerIds.Add(sessionSpeaker.SpeakerId);
                }
            }
        }

        return conference with
        {
            SessionCount = sessionCount,
            InvitedSpeakerCount = invitedSpeakerIds.Count,
            AcceptedSpeakerCount = acceptedSpeakerIds.Count
        };
    }
}
