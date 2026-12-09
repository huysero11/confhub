using ConfHub.Domain.Common;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Schedules.Events;

namespace ConfHub.Application.Tests.Schedules;

// BR69–BR74: chỉnh tay bản nháp, công bố, thay thế bản đang công bố.
public class ScheduleVersionEditTests
{
    private static readonly DateTime _now = new(2026, 12, 2, 3, 0, 0, DateTimeKind.Utc);
    private static readonly Guid _dayId = Guid.NewGuid();
    private static readonly Guid _roomId = Guid.NewGuid();

    // Đổi chỗ phiên đã có dòng (giữ ghim); phiên mới chưa có dòng thì thêm dòng.
    [Fact]
    public void PlaceSessionMovesItemAndAddsNewSession()
    {
        var placedSessionId = Guid.NewGuid();
        var newSessionId = Guid.NewGuid();
        var otherRoomId = Guid.NewGuid();
        var version = CreateDraft(placedSessionId);
        version.SetLocked(placedSessionId, true);

        version.PlaceSession(placedSessionId, _dayId, new TimeOnly(10, 0), otherRoomId);
        version.PlaceSession(newSessionId, _dayId, new TimeOnly(13, 0), _roomId);

        var moved = version.FindScheduleItem(placedSessionId)!;
        Assert.Equal(new TimeOnly(10, 0), moved.StartTime);
        Assert.Equal(otherRoomId, moved.RoomId);
        Assert.True(moved.IsLocked);
        var added = version.FindScheduleItem(newSessionId)!;
        Assert.True(added.IsPlaced);
        Assert.Equal(2, version.Items.Count);
    }

    // BTC tự bỏ xếp: mất vị trí, mất ghim, không ghi lý do.
    [Fact]
    public void UnplaceSessionClearsPlacementLockAndReason()
    {
        var sessionId = Guid.NewGuid();
        var version = CreateDraft(sessionId);
        version.SetLocked(sessionId, true);

        version.UnplaceSession(sessionId);

        var item = version.FindScheduleItem(sessionId)!;
        Assert.False(item.IsPlaced);
        Assert.Null(item.StartTime);
        Assert.False(item.IsLocked);
        Assert.Null(item.UnplacedReason);
    }

    [Fact]
    public void OnlyPlacedSessionCanBeLocked()
    {
        var sessionId = Guid.NewGuid();
        var version = CreateDraft(sessionId);
        version.UnplaceSession(sessionId);

        AssertCode(() => version.SetLocked(sessionId, true), ScheduleErrorCodes.SessionNotPlaced);
        AssertCode(() => version.SetLocked(Guid.NewGuid(), true), ScheduleErrorCodes.SessionNotPlaced);

        // Bỏ ghim thì luôn được.
        version.SetLocked(sessionId, false);
    }

    [Fact]
    public void OnlyDraftCanBeEditedOrPublished()
    {
        var running = ScheduleVersion.StartRun(Guid.NewGuid(), 1, ScheduleMethod.Annealing, ScheduleWeights.Default);
        AssertCode(() => running.EnsureEditable(_now), ScheduleErrorCodes.ScheduleNotEditable);

        var draft = CreateDraft(Guid.NewGuid());
        draft.EnsureEditable(_now);
        draft.Publish(_now, null);
        AssertCode(() => draft.EnsureEditable(_now), ScheduleErrorCodes.ScheduleNotEditable);
        AssertCode(() => draft.Publish(_now, null), ScheduleErrorCodes.ScheduleNotEditable);
    }

    // BR74: ghi thời điểm công bố, phát sự kiện kèm bản công bố trước đó.
    [Fact]
    public void PublishRecordsTimeAndRaisesEvent()
    {
        var draft = CreateDraft(Guid.NewGuid());
        var previousVersionId = Guid.NewGuid();

        draft.Publish(_now, previousVersionId);

        Assert.Equal(ScheduleVersionStatus.Published, draft.Status);
        Assert.Equal(_now, draft.PublishedAt);
        var published = Assert.IsType<SchedulePublished>(Assert.Single(draft.DomainEvents));
        Assert.Equal(draft.ConferenceId, published.ConferenceId);
        Assert.Equal(draft.Id, published.VersionId);
        Assert.Equal(previousVersionId, published.PreviousVersionId);
    }

    [Fact]
    public void OnlyPublishedVersionCanBeSuperseded()
    {
        var draft = CreateDraft(Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(draft.Supersede);

        draft.Publish(_now, null);
        draft.Supersede();

        Assert.Equal(ScheduleVersionStatus.Superseded, draft.Status);
    }

    [Fact]
    public void UpdateScoreStoresLatestMetrics()
    {
        var draft = CreateDraft(Guid.NewGuid());

        draft.UpdateScore(new ScheduleScore(7, 0.5, 40, 0.25));

        Assert.Equal(7, draft.ConflictCount);
        Assert.Equal(0.5, draft.LoadStdDev);
        Assert.Equal(40, draft.WastedSeats);
        Assert.Equal(0.25, draft.Objective);
    }

    private static ScheduleVersion CreateDraft(Guid sessionId)
    {
        var version = ScheduleVersion.StartRun(Guid.NewGuid(), 1, ScheduleMethod.Annealing, ScheduleWeights.Default);
        var item = new ScheduleItemInput(sessionId, _dayId, new TimeOnly(9, 0), _roomId, null);
        version.Complete([item], new ScheduleScore(0, 0, 0, 0), 1);
        return version;
    }

    private static void AssertCode(Action action, string code)
    {
        var error = Assert.Throws<DomainException>(action);
        Assert.Equal(code, error.Code);
    }
}
