using ConfHub.Application.Rooms;
using ConfHub.Application.Schedules;
using ConfHub.Application.Tests.Conferences;
using ConfHub.Domain.Common;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;
using ConfHub.Domain.Speakers;
using ConfHub.Scheduling.Constraints;
using ConfHub.Scheduling.Objective;

namespace ConfHub.Application.Tests.Schedules;

// BR63: dựng bài toán từ dữ liệu hội nghị (Guid, giờ) → thư viện (số nguyên, phút) và đổi kết quả về lại.
public class SchedulingModelTests
{
    private static readonly Guid _longId = Guid.NewGuid();
    private static readonly Guid _hoaId = Guid.NewGuid();

    // Ngày 1: 08:00–17:00 nghỉ trưa 11:30–13:00; ngày 2: 08:00–17:00.
    [Fact]
    public void BuildsTimelineWithoutBreakSlots()
    {
        var setup = CreateSetup();
        var model = SchedulingModel.Build(setup.Input);

        Assert.NotNull(model.Problem);
        Assert.Equal(2, model.Problem.Days.Count);
        Assert.Equal(480, model.Problem.Days[0].StartMinute);
        Assert.Equal(1020, model.Problem.Days[0].EndMinute);
        Assert.Equal(690, model.Problem.Days[0].Breaks[0].StartMinute);
        Assert.NotNull(model.FindSlotIndex(setup.FirstDayId, new TimeOnly(9, 0)));
        Assert.NotNull(model.FindSlotIndex(setup.SecondDayId, new TimeOnly(8, 0)));

        // Bắt đầu trong khung nghỉ, ngoài giờ ngày, ngày lạ → không phải mốc của bài toán.
        Assert.Null(model.FindSlotIndex(setup.FirstDayId, new TimeOnly(12, 0)));
        Assert.Null(model.FindSlotIndex(setup.FirstDayId, new TimeOnly(7, 45)));
        Assert.Null(model.FindSlotIndex(Guid.NewGuid(), new TimeOnly(9, 0)));
    }

    // Chỉ diễn giả đã nhận lời ràng buộc giờ: A và D cùng có Long (Accepted) → chung mã diễn giả;
    // Hoa mới Pending ở A nên giờ rảnh của Hoa không được đưa vào bài toán.
    [Fact]
    public void OnlyAcceptedSpeakersConstrainSessions()
    {
        var setup = CreateSetup();
        var model = SchedulingModel.Build(setup.Input);
        var problem = model.Problem!;

        Assert.True(model.TryGetSessionNumber(setup.SessionA.Id, out var sessionA));
        Assert.True(model.TryGetSessionNumber(setup.SessionD.Id, out var sessionD));
        Assert.Single(problem.GetSession(sessionA).SpeakerIds);
        Assert.Equal(problem.GetSession(sessionA).SpeakerIds, problem.GetSession(sessionD).SpeakerIds);
        Assert.Single(problem.SpeakerAvailabilities);
    }

    // Long chỉ rảnh 09:00–11:00 ngày 1 → phiên 60 phút của Long chỉ bắt đầu được 09:00 … 10:00.
    [Fact]
    public void SpeakerAvailabilityLimitsStartSlots()
    {
        var setup = CreateSetup();
        var model = SchedulingModel.Build(setup.Input);
        model.TryGetSessionNumber(setup.SessionA.Id, out var sessionA);

        var validStarts = model.Problem!.GetValidStartSlots(sessionA);

        Assert.Equal(5, validStarts.Count);
        Assert.Contains(model.FindSlotIndex(setup.FirstDayId, new TimeOnly(9, 0))!.Value, validStarts);
        Assert.Contains(model.FindSlotIndex(setup.FirstDayId, new TimeOnly(10, 0))!.Value, validStarts);
    }

    // Ma trận W và quy mô ước lượng: 2 đăng ký cùng quan tâm A và B → W[A][B] = 2, quy mô A = 2.
    [Fact]
    public void InterestsBuildCoInterestMatrix()
    {
        var setup = CreateSetup();
        var model = SchedulingModel.Build(setup.Input);
        model.TryGetSessionNumber(setup.SessionA.Id, out var sessionA);
        model.TryGetSessionNumber(setup.SessionB.Id, out var sessionB);

        Assert.Equal(2, model.Problem!.InterestMatrix.Get(sessionA, sessionB));
        Assert.Equal(2, model.Problem.GetSessionSize(sessionA));
        Assert.Equal(4, model.InterestEntries.Count);
    }

    // Chạy M3 rồi đổi kết quả về: mỗi phiên một dòng, phiên đã xếp có đủ ngày / giờ / phòng của hội nghị
    // và lịch đổi ngược lại không vi phạm ràng buộc nào.
    [Fact]
    public void ToItemsMapsEveryPlacementBack()
    {
        var setup = CreateSetup();
        var model = SchedulingModel.Build(setup.Input);
        var result = ScheduleRunMethods.Run(model.Problem!, ScheduleMethod.LocalSearch, ObjectiveWeights.Default);

        var items = model.ToItems(result);

        Assert.Equal(setup.Input.Sessions.Count, items.Count);
        var roomIds = setup.Input.Rooms.Select(room => room.Id).ToList();
        var version = ScheduleVersion.StartRun(Guid.NewGuid(), 1, ScheduleMethod.LocalSearch, ScheduleWeights.Default);
        version.Complete(items, new ScheduleScore(0, 0, 0, 0), 1);
        foreach (var item in version.Items)
        {
            Assert.True(item.IsPlaced);
            Assert.Contains(item.RoomId!.Value, roomIds);
            Assert.NotNull(model.FindSlotIndex(item.ConferenceDayId!.Value, item.StartTime!.Value));
        }

        var evaluation = ScheduleEvaluator.Evaluate(model, version.Items, ScheduleWeights.Default);
        Assert.Empty(evaluation.Violations);
        Assert.Equal(4, evaluation.Metrics.PlacedCount);
    }

    // Xếp lại (BR79): chỉ phiên được truyền vào giữ cờ ghim ở bản mới.
    [Fact]
    public void ToItemsKeepsLockOfGivenSessions()
    {
        var setup = CreateSetup();
        var model = SchedulingModel.Build(setup.Input);
        var result = ScheduleRunMethods.Run(model.Problem!, ScheduleMethod.LocalSearch, ObjectiveWeights.Default);
        Assert.True(model.TryGetSessionNumber(setup.SessionA.Id, out var sessionNumberA));

        var items = model.ToItems(result, new HashSet<int> { sessionNumberA });

        Assert.True(Assert.Single(items, item => item.SessionId == setup.SessionA.Id).IsLocked);
        Assert.Single(items, item => item.IsLocked);
    }

    // Phiên không xếp được → dòng chưa xếp kèm lý do JSON theo mã ràng buộc (BR67).
    [Fact]
    public void UnplacedSessionCarriesReasonCodes()
    {
        // Phiên 180 phút của Long, mà Long chỉ rảnh 09:00–11:00 → không mốc nào hợp lệ (H5).
        var setup = CreateSetup();
        var tooLong = CreateSession(Guid.NewGuid(), "Quá dài", 180, _longId);
        var sessions = new List<Session>(setup.Input.Sessions) { tooLong };
        var rooms = new List<RoomResponse> { new(Guid.NewGuid(), "P101", 100) };
        var input = setup.Input with { Sessions = sessions, Rooms = rooms, Days = [setup.Input.Days[0]] };

        var model = SchedulingModel.Build(input);
        var items = model.ToItems(ScheduleRunMethods.Run(model.Problem!, ScheduleMethod.LocalSearch, ObjectiveWeights.Default));

        var tooLongItem = Assert.Single(items, item => item.SessionId == tooLong.Id);
        Assert.Null(tooLongItem.RoomId);
        var reason = UnplacedReasons.Parse(tooLongItem.UnplacedReason);
        Assert.NotNull(reason);
        Assert.Contains(nameof(ConstraintCode.H5), reason.Keys);
    }

    // Hội nghị chưa có phòng: không dựng được bài toán; kiểm lại trả chỉ số 0, không lỗi.
    [Fact]
    public void NoRoomsMeansNoProblem()
    {
        var setup = CreateSetup();
        var model = SchedulingModel.Build(setup.Input with { Rooms = [] });

        Assert.Null(model.Problem);
        var evaluation = ScheduleEvaluator.Evaluate(model, [], ScheduleWeights.Default);
        Assert.Equal(0, evaluation.Metrics.SessionCount);
    }

    // Giờ đã lưu không còn là mốc (vd ngày bị thêm khung nghỉ) → vi phạm H5 thay vì lỗi.
    [Fact]
    public void StoredPlacementOutsideTimelineIsH5Violation()
    {
        var setup = CreateSetup();
        var model = SchedulingModel.Build(setup.Input);
        var version = ScheduleVersion.StartRun(Guid.NewGuid(), 1, ScheduleMethod.LocalSearch, ScheduleWeights.Default);
        version.Complete(
            [new ScheduleItemInput(setup.SessionB.Id, setup.FirstDayId, new TimeOnly(12, 0), setup.Input.Rooms[0].Id, null)],
            new ScheduleScore(0, 0, 0, 0),
            1);

        var evaluation = ScheduleEvaluator.Evaluate(model, version.Items, ScheduleWeights.Default);

        var violation = Assert.Single(evaluation.Violations);
        Assert.Equal("H5", violation.Code);
        Assert.Equal(new List<Guid> { setup.SessionB.Id }, violation.SessionIds);
        Assert.Equal(0, evaluation.Metrics.PlacedCount);
    }

    // A, B, D cùng 09:00–10:00 ở một phòng (có 2 phòng): H1 (A, D cùng Long), H3 từng cặp, H2 mỗi mốc 15 phút
    // → thư viện báo H2 4 lần giống hệt nhau; kiểm lại chỉ giữ một.
    [Fact]
    public void RepeatedViolationIsReportedOnce()
    {
        var setup = CreateSetup();
        var model = SchedulingModel.Build(setup.Input);
        var roomId = setup.Input.Rooms[0].Id;
        var version = ScheduleVersion.StartRun(Guid.NewGuid(), 1, ScheduleMethod.LocalSearch, ScheduleWeights.Default);
        version.Complete(
            [
                new ScheduleItemInput(setup.SessionA.Id, setup.FirstDayId, new TimeOnly(9, 0), roomId, null),
                new ScheduleItemInput(setup.SessionB.Id, setup.FirstDayId, new TimeOnly(9, 0), roomId, null),
                new ScheduleItemInput(setup.SessionD.Id, setup.FirstDayId, new TimeOnly(9, 0), roomId, null),
            ],
            new ScheduleScore(0, 0, 0, 0),
            1);

        var evaluation = ScheduleEvaluator.Evaluate(model, version.Items, ScheduleWeights.Default);

        Assert.Single(evaluation.Violations, violation => violation.Code == "H1");
        Assert.Equal(3, evaluation.Violations.Count(violation => violation.Code == "H3"));
        Assert.Single(evaluation.Violations, violation => violation.Code == "H2");
        Assert.Equal(5, evaluation.Metrics.ViolationCount);
    }

    // ---------- DỮ LIỆU MẪU (gần ví dụ 6.5) ----------
    private static Setup CreateSetup()
    {
        var conference = ConferenceTestData.Create();
        var days = conference.Days.OrderBy(day => day.Date).ToList();
        conference.AddBreak(days[0].Id, "Nghỉ trưa", TimeRange.Create(new TimeOnly(11, 30), new TimeOnly(13, 0)));

        var sessionA = CreateSession(conference.Id, "A", 60, _longId);
        sessionA.InviteSpeaker(_hoaId);
        var sessionB = CreateSession(conference.Id, "B", 60, null);
        var sessionC = CreateSession(conference.Id, "C", 90, null);
        var sessionD = CreateSession(conference.Id, "D", 60, _longId);

        var availabilities = new List<SpeakerAvailability>
        {
            SpeakerAvailability.Create(days[0].Id, _longId, TimeRange.Create(new TimeOnly(9, 0), new TimeOnly(11, 0))),
            SpeakerAvailability.Create(days[0].Id, _hoaId, TimeRange.Create(new TimeOnly(14, 0), new TimeOnly(15, 0))),
        };
        var firstRegistration = Guid.NewGuid();
        var secondRegistration = Guid.NewGuid();
        var interests = new List<InterestPair>
        {
            new(firstRegistration, sessionA.Id),
            new(firstRegistration, sessionB.Id),
            new(secondRegistration, sessionA.Id),
            new(secondRegistration, sessionB.Id),
        };
        var rooms = new List<RoomResponse> { new(Guid.NewGuid(), "P101", 100), new(Guid.NewGuid(), "P102", 40) };

        var input = new SchedulingInput(days, rooms, [sessionA, sessionB, sessionC, sessionD], availabilities, interests);
        return new Setup(input, days[0].Id, days[1].Id, sessionA, sessionB, sessionD);
    }

    private static Session CreateSession(Guid conferenceId, string title, int durationMinutes, Guid? acceptedSpeakerId)
    {
        var session = Session.Create(conferenceId, new SessionDetails(null, title, title, null, null, durationMinutes, null));
        if (acceptedSpeakerId.HasValue)
        {
            session.InviteSpeaker(acceptedSpeakerId.Value);
            session.RespondInvitation(acceptedSpeakerId.Value, InvitationStatus.Accepted);
        }

        return session;
    }

    private sealed record Setup(
        SchedulingInput Input,
        Guid FirstDayId,
        Guid SecondDayId,
        Session SessionA,
        Session SessionB,
        Session SessionD);
}
