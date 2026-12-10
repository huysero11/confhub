using ConfHub.Domain.Common;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Tests.Schedules;

// BR79: bản xếp lại chép vị trí + ghim BTC chọn từ bản gốc; bản gốc phải có lịch.
public class ScheduleVersionRescheduleTests
{
    private static readonly DateTime _now = new(2026, 12, 2, 3, 0, 0, DateTimeKind.Utc);
    private static readonly Guid _dayId = Guid.NewGuid();
    private static readonly Guid _roomId = Guid.NewGuid();

    // Ghim theo lựa chọn ở hộp xếp lại (không theo bản gốc); phiên chưa xếp không nhận ghim; bản gốc không đổi.
    [Fact]
    public void StartRescheduleCopiesPlacementsAndChosenLocks()
    {
        var unlockedId = Guid.NewGuid();
        var lockedId = Guid.NewGuid();
        var unplacedId = Guid.NewGuid();
        var weights = new ScheduleWeights(0.5, 0.3, 0.2);
        var baseVersion = ScheduleVersion.StartRun(Guid.NewGuid(), 2, ScheduleMethod.LocalSearch, weights);
        baseVersion.Complete(
            [
                new ScheduleItemInput(unlockedId, _dayId, new TimeOnly(9, 0), _roomId, null),
                new ScheduleItemInput(lockedId, _dayId, new TimeOnly(10, 0), _roomId, null),
                new ScheduleItemInput(unplacedId, null, null, null, "{\"H1\":3}"),
            ],
            new ScheduleScore(0, 0, 0, 0),
            1);
        baseVersion.SetLocked(unlockedId, true);

        var version = ScheduleVersion.StartReschedule(baseVersion.ConferenceId, 3, baseVersion, new HashSet<Guid> { lockedId, unplacedId });

        Assert.Equal(ScheduleVersionStatus.Running, version.Status);
        Assert.Equal(ScheduleMethod.Reschedule, version.Method);
        Assert.Equal(3, version.Number);
        Assert.Equal(baseVersion.Id, version.BaseVersionId);
        Assert.Equal(weights, version.Weights);
        Assert.Equal(3, version.Items.Count);

        var unlockedItem = version.FindScheduleItem(unlockedId)!;
        Assert.Equal(new TimeOnly(9, 0), unlockedItem.StartTime);
        Assert.Equal(_roomId, unlockedItem.RoomId);
        Assert.False(unlockedItem.IsLocked);
        Assert.True(version.FindScheduleItem(lockedId)!.IsLocked);
        var unplacedItem = version.FindScheduleItem(unplacedId)!;
        Assert.False(unplacedItem.IsPlaced);
        Assert.False(unplacedItem.IsLocked);
        Assert.Equal("{\"H1\":3}", unplacedItem.UnplacedReason);

        Assert.True(baseVersion.FindScheduleItem(unlockedId)!.IsLocked);
        Assert.False(baseVersion.FindScheduleItem(lockedId)!.IsLocked);
    }

    // Bản đang chạy, bản lỗi, bản không phiên nào có vị trí → không làm gốc được; bản nháp / đã công bố thì được.
    [Fact]
    public void BaseVersionMustHavePlacements()
    {
        var running = ScheduleVersion.StartRun(Guid.NewGuid(), 1, ScheduleMethod.Annealing, ScheduleWeights.Default);
        AssertCode(() => running.EnsureUsableAsBase(_now), ScheduleErrorCodes.InvalidBaseVersion);

        var failed = ScheduleVersion.StartRun(Guid.NewGuid(), 2, ScheduleMethod.Annealing, ScheduleWeights.Default);
        failed.MarkFailed();
        AssertCode(() => failed.EnsureUsableAsBase(_now), ScheduleErrorCodes.InvalidBaseVersion);

        var nothingPlaced = ScheduleVersion.StartRun(Guid.NewGuid(), 3, ScheduleMethod.Annealing, ScheduleWeights.Default);
        nothingPlaced.Complete([new ScheduleItemInput(Guid.NewGuid(), null, null, null, null)], new ScheduleScore(0, 0, 0, 0), 1);
        AssertCode(() => nothingPlaced.EnsureUsableAsBase(_now), ScheduleErrorCodes.InvalidBaseVersion);

        var draft = ScheduleVersion.StartRun(Guid.NewGuid(), 4, ScheduleMethod.Annealing, ScheduleWeights.Default);
        draft.Complete([new ScheduleItemInput(Guid.NewGuid(), _dayId, new TimeOnly(9, 0), _roomId, null)], new ScheduleScore(0, 0, 0, 0), 1);
        draft.EnsureUsableAsBase(_now);
        draft.Publish(_now, null);
        draft.EnsureUsableAsBase(_now);
    }

    private static void AssertCode(Action action, string code)
    {
        var error = Assert.Throws<DomainException>(action);
        Assert.Equal(code, error.Code);
    }
}
