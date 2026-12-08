using ConfHub.Domain.Common;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Tests.Schedules;

public class ScheduleVersionTests
{
    // CreatedAt chưa được AuditInterceptor gán (= DateTime.MinValue) → "vừa tạo" là MinValue cộng một chút.
    private static readonly DateTime _justStarted = DateTime.MinValue.AddMinutes(1);

    [Fact]
    public void StartRunCreatesRunningVersionWithWeights()
    {
        var conferenceId = Guid.NewGuid();
        var version = ScheduleVersion.StartRun(conferenceId, 3, ScheduleMethod.Annealing, new ScheduleWeights(0.9, 0.05, 0.05));

        Assert.NotEqual(Guid.Empty, version.Id);
        Assert.Equal(conferenceId, version.ConferenceId);
        Assert.Equal(3, version.Number);
        Assert.Equal(ScheduleVersionStatus.Running, version.Status);
        Assert.Equal(new ScheduleWeights(0.9, 0.05, 0.05), version.Weights);
        Assert.Empty(version.Items);
    }

    [Fact]
    public void CompleteStoresItemsAndScoreThenBecomesDraft()
    {
        var version = StartRun();
        var dayId = Guid.NewGuid();
        var roomId = Guid.NewGuid();
        var placedSessionId = Guid.NewGuid();
        var unplacedSessionId = Guid.NewGuid();

        version.Complete(
            [
                new ScheduleItemInput(placedSessionId, dayId, new TimeOnly(9, 0), roomId, null),
                new ScheduleItemInput(unplacedSessionId, null, null, null, "{\"H1\":2}"),
            ],
            new ScheduleScore(5, 0.5, 164, 0.145),
            1800);

        Assert.Equal(ScheduleVersionStatus.Draft, version.Status);
        Assert.Equal(5, version.ConflictCount);
        Assert.Equal(164, version.WastedSeats);
        Assert.Equal(1800, version.DurationMs);
        var placed = Assert.Single(version.Items, item => item.SessionId == placedSessionId);
        Assert.True(placed.IsPlaced);
        Assert.Equal(new TimeOnly(9, 0), placed.StartTime);
        Assert.Null(placed.UnplacedReason);
        var unplaced = Assert.Single(version.Items, item => item.SessionId == unplacedSessionId);
        Assert.False(unplaced.IsPlaced);
        Assert.Equal("{\"H1\":2}", unplaced.UnplacedReason);
    }

    // Thiếu một trong ngày / giờ / phòng thì dòng là chưa xếp: không lưu nửa vị trí.
    [Fact]
    public void PartialPlacementIsStoredAsUnplaced()
    {
        var version = StartRun();
        version.Complete([new ScheduleItemInput(Guid.NewGuid(), Guid.NewGuid(), new TimeOnly(9, 0), null, null)], Score(), 1);

        var item = Assert.Single(version.Items);
        Assert.False(item.IsPlaced);
        Assert.Null(item.ConferenceDayId);
        Assert.Null(item.StartTime);
    }

    [Fact]
    public void OnlyRunningVersionReceivesResult()
    {
        var version = StartRun();
        version.Complete([], Score(), 1);

        Assert.Throws<InvalidOperationException>(() => version.Complete([], Score(), 1));
        Assert.Throws<InvalidOperationException>(version.MarkFailed);
    }

    // BR65: Running quá 10 phút coi là Failed; các trạng thái khác không đổi theo thời gian.
    [Fact]
    public void RunningVersionTimesOutAfterTenMinutes()
    {
        var createdAt = new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

        Assert.Equal(
            ScheduleVersionStatus.Running,
            ScheduleVersion.EffectiveStatus(ScheduleVersionStatus.Running, createdAt, createdAt.AddMinutes(9)));
        Assert.Equal(
            ScheduleVersionStatus.Failed,
            ScheduleVersion.EffectiveStatus(ScheduleVersionStatus.Running, createdAt, createdAt.AddMinutes(10)));
        Assert.Equal(
            ScheduleVersionStatus.Draft,
            ScheduleVersion.EffectiveStatus(ScheduleVersionStatus.Draft, createdAt, createdAt.AddDays(1)));
    }

    [Fact]
    public void OnlyDraftOrFailedVersionCanBeDeleted()
    {
        var running = StartRun();
        var error = Assert.Throws<DomainException>(() => running.EnsureDeletable(_justStarted));
        Assert.Equal(ScheduleErrorCodes.VersionNotDeletable, error.Code);

        // Running đã quá hạn được coi là Failed nên xóa được.
        running.EnsureDeletable(_justStarted.AddMinutes(10));

        var failed = StartRun();
        failed.MarkFailed();
        failed.EnsureDeletable(_justStarted);

        var draft = StartRun();
        draft.Complete([], Score(), 1);
        draft.EnsureDeletable(_justStarted);
    }

    // BR78: xóa phòng / ngày → vị trí ở đó về chưa xếp, mất ghim, ghi lý do; vị trí khác giữ nguyên.
    [Fact]
    public void UnplaceRoomAndDayOnlyTouchMatchingItems()
    {
        var firstDayId = Guid.NewGuid();
        var secondDayId = Guid.NewGuid();
        var roomId = Guid.NewGuid();
        var otherRoomId = Guid.NewGuid();
        var version = StartRun();
        version.Complete(
            [
                new ScheduleItemInput(Guid.NewGuid(), firstDayId, new TimeOnly(9, 0), roomId, null),
                new ScheduleItemInput(Guid.NewGuid(), firstDayId, new TimeOnly(9, 0), otherRoomId, null),
                new ScheduleItemInput(Guid.NewGuid(), secondDayId, new TimeOnly(9, 0), otherRoomId, null),
            ],
            Score(),
            1);

        version.UnplaceRoom(roomId, "{\"RoomRemoved\":1}");
        version.UnplaceDay(secondDayId, "{\"DayRemoved\":1}");

        Assert.Equal(1, version.Items.Count(item => item.IsPlaced));
        Assert.Single(version.Items, item => item.UnplacedReason == "{\"RoomRemoved\":1}");
        Assert.Single(version.Items, item => item.UnplacedReason == "{\"DayRemoved\":1}");
    }

    private static ScheduleVersion StartRun()
    {
        return ScheduleVersion.StartRun(Guid.NewGuid(), 1, ScheduleMethod.LocalSearch, ScheduleWeights.Default);
    }

    private static ScheduleScore Score()
    {
        return new ScheduleScore(0, 0, 0, 0);
    }
}
