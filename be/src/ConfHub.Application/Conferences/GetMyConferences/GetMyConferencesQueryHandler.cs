using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Equipment.Specifications;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Application.Rooms.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Equipment;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Conferences.GetMyConferences;

public sealed class GetMyConferencesQueryHandler(
    ICurrentUser currentUser,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Room> roomRepository,
    IReadRepository<Session> sessionRepository,
    IReadRepository<Registration> registrationRepository,
    IReadRepository<SessionEquipmentRequest> equipmentRequestRepository,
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
        var roomCounts = CountByConference(roomConferenceIds);

        var sessions = await sessionRepository.ListAsync(new SessionsByConferencesSpec(conferenceIds), cancellationToken);

        // Việc BTC cần xử lý: đăng ký và yêu cầu thiết bị đang chờ duyệt, đếm cùng cách với phòng.
        var registrationConferenceIds = await registrationRepository.ListAsync(
            new PendingRegistrationConferenceIdsSpec(conferenceIds), cancellationToken);
        var pendingRegistrationCounts = CountByConference(registrationConferenceIds);
        var pendingEquipmentCounts = await CountPendingEquipmentAsync(sessions, cancellationToken);

        var nowUtc = venueClock.UtcNow;
        for (var i = 0; i < conferences.Count; i++)
        {
            roomCounts.TryGetValue(conferences[i].Id, out var roomCount);
            pendingRegistrationCounts.TryGetValue(conferences[i].Id, out var pendingRegistrationCount);
            pendingEquipmentCounts.TryGetValue(conferences[i].Id, out var pendingEquipmentRequestCount);

            // BR42: hội nghị đang mở mà đã qua hạn hiện là đã đóng.
            var status = Conference.EffectiveStatus(
                Enum.Parse<ConferenceStatus>(conferences[i].Status), conferences[i].RegistrationCloseAt, nowUtc);

            conferences[i] = CountSessionsAndSpeakers(
                conferences[i] with
                {
                    RoomCount = roomCount,
                    Status = status.ToString(),
                    PendingRegistrationCount = pendingRegistrationCount,
                    PendingEquipmentRequestCount = pendingEquipmentRequestCount
                },
                sessions);
        }

        return conferences;
    }

    // Helper của Handle (cùng lớp): mỗi dòng là ConferenceId của một thứ cần đếm, VD {A, A, B} → A: 2, B: 1.
    private static Dictionary<Guid, int> CountByConference(List<Guid> conferenceIds)
    {
        var counts = new Dictionary<Guid, int>();
        foreach (var conferenceId in conferenceIds)
        {
            counts.TryGetValue(conferenceId, out var count);
            counts[conferenceId] = count + 1;
        }

        return counts;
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

    // Helper của Handle (cùng lớp): yêu cầu thiết bị chỉ biết phiên của mình → đổi sang hội nghị của phiên rồi đếm.
    private async Task<Dictionary<Guid, int>> CountPendingEquipmentAsync(List<Session> sessions, CancellationToken cancellationToken)
    {
        var conferenceIdsBySession = sessions.ToDictionary(session => session.Id, session => session.ConferenceId);
        var pendingSessionIds = await equipmentRequestRepository.ListAsync(
            new PendingEquipmentSessionIdsSpec(conferenceIdsBySession.Keys.ToList()), cancellationToken);

        var conferenceIds = new List<Guid>();
        foreach (var sessionId in pendingSessionIds)
        {
            conferenceIds.Add(conferenceIdsBySession[sessionId]);
        }

        return CountByConference(conferenceIds);
    }
}
