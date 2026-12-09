using ConfHub.Application.Schedules;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Tests.Schedules;

// BR75: ai nhận email khi công bố — lần đầu mọi người, lần sau chỉ người của phiên đổi vị trí.
public class PublishAudienceCalculatorTests
{
    private static readonly Guid _dayId = Guid.NewGuid();
    private static readonly Guid _roomId = Guid.NewGuid();
    private static readonly Guid _otherRoomId = Guid.NewGuid();

    // Long trình bày A và cũng đăng ký tham dự (gộp vai); Lan quan tâm A, B; Mai không quan tâm phiên nào.
    private static readonly Guid _longId = Guid.NewGuid();
    private static readonly Guid _lanId = Guid.NewGuid();
    private static readonly Guid _maiId = Guid.NewGuid();
    private static readonly Guid _longRegistrationId = Guid.NewGuid();
    private static readonly Guid _lanRegistrationId = Guid.NewGuid();
    private static readonly Guid _maiRegistrationId = Guid.NewGuid();

    [Fact]
    public void FirstPublishReachesEveryApprovedAttendeeAndAcceptedSpeaker()
    {
        var setup = CreateSetup();
        var items = CreateItems(
            Placed(setup.SessionA, 9, _roomId),
            Placed(setup.SessionB, 10, _roomId),
            Placed(setup.SessionC, 11, _roomId));

        var audience = PublishAudienceCalculator.Calculate(items, null, setup.Input, setup.Attendees);

        Assert.True(audience.IsFirstPublish);
        Assert.Empty(audience.ChangedSessionIds);
        Assert.True(audience.RecipientUserIds.SetEquals([_longId, _lanId, _maiId]));
    }

    // Chỉ A đổi phòng → diễn giả của A (Long) và người quan tâm A (Lan); Mai không liên quan.
    [Fact]
    public void RepublishReachesOnlyPeopleOfMovedSessions()
    {
        var setup = CreateSetup();
        var previousItems = CreateItems(
            Placed(setup.SessionA, 9, _roomId),
            Placed(setup.SessionB, 10, _roomId),
            Placed(setup.SessionC, 11, _roomId));
        var items = CreateItems(
            Placed(setup.SessionA, 9, _otherRoomId),
            Placed(setup.SessionB, 10, _roomId),
            Placed(setup.SessionC, 11, _roomId));

        var audience = PublishAudienceCalculator.Calculate(items, previousItems, setup.Input, setup.Attendees);

        Assert.False(audience.IsFirstPublish);
        Assert.True(audience.ChangedSessionIds.SetEquals([setup.SessionA.Id]));
        Assert.True(audience.RecipientUserIds.SetEquals([_longId, _lanId]));
    }

    // Đổi giờ, chưa xếp → đã xếp đều tính là đổi; phiên chỉ có ở bản mới (thêm sau) thì không.
    [Fact]
    public void ChangedSessionsCompareDayTimeAndRoom()
    {
        var setup = CreateSetup();
        var newSessionId = Guid.NewGuid();
        var previousItems = CreateItems(
            Placed(setup.SessionA, 9, _roomId),
            Placed(setup.SessionB, 10, _roomId),
            new ScheduleItemInput(setup.SessionC.Id, null, null, null, "{\"H2\":3}"));
        var items = CreateItems(
            Placed(setup.SessionA, 9, _roomId),
            Placed(setup.SessionB, 14, _roomId),
            Placed(setup.SessionC, 11, _roomId),
            new ScheduleItemInput(newSessionId, _dayId, new TimeOnly(15, 0), _roomId, null));

        var changedSessionIds = PublishAudienceCalculator.FindChangedSessionIds(items, previousItems);

        Assert.True(changedSessionIds.SetEquals([setup.SessionB.Id, setup.SessionC.Id]));
    }

    // ---------- HELPER ----------
    private static ScheduleItemInput Placed(Session session, int startHour, Guid roomId)
    {
        return new ScheduleItemInput(session.Id, _dayId, new TimeOnly(startHour, 0), roomId, null);
    }

    private static IReadOnlyCollection<ScheduleItem> CreateItems(params ScheduleItemInput[] inputs)
    {
        var version = ScheduleVersion.StartRun(Guid.NewGuid(), 1, ScheduleMethod.Annealing, ScheduleWeights.Default);
        version.Complete(inputs, new ScheduleScore(0, 0, 0, 0), 1);
        return version.Items;
    }

    private static Setup CreateSetup()
    {
        var conferenceId = Guid.NewGuid();
        var sessionA = CreateSession(conferenceId, "A", _longId);
        var sessionB = CreateSession(conferenceId, "B", null);
        var sessionC = CreateSession(conferenceId, "C", null);

        var interestPairs = new List<InterestPair>
        {
            new(_lanRegistrationId, sessionA.Id),
            new(_lanRegistrationId, sessionB.Id),
        };
        var input = new SchedulingInput([], [], [sessionA, sessionB, sessionC], [], interestPairs);
        var attendees = new List<ApprovedAttendee>
        {
            new(_longRegistrationId, _longId),
            new(_lanRegistrationId, _lanId),
            new(_maiRegistrationId, _maiId),
        };

        return new Setup(input, attendees, sessionA, sessionB, sessionC);
    }

    private static Session CreateSession(Guid conferenceId, string title, Guid? acceptedSpeakerId)
    {
        var session = Session.Create(conferenceId, new SessionDetails(null, title, title, null, null, 60, null));
        if (acceptedSpeakerId.HasValue)
        {
            session.InviteSpeaker(acceptedSpeakerId.Value);
            session.RespondInvitation(acceptedSpeakerId.Value, InvitationStatus.Accepted);
        }

        return session;
    }

    private sealed record Setup(
        SchedulingInput Input,
        List<ApprovedAttendee> Attendees,
        Session SessionA,
        Session SessionB,
        Session SessionC);
}
