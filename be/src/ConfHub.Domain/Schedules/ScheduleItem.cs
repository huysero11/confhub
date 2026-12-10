using ConfHub.Domain.Common;

namespace ConfHub.Domain.Schedules;

// vị trí của một session trong lịch
public sealed class ScheduleItem : BaseEntity
{
    internal ScheduleItem(Guid versionId, ScheduleItemInput input)
    {
        Id = Guid.CreateVersion7();
        VersionId = versionId;
        SessionId = input.SessionId;

        // Ba cột ngày / giờ / phòng cùng có hoặc cùng null (erd.md mục 4).
        if (input.ConferenceDayId.HasValue && input.StartTime.HasValue && input.RoomId.HasValue)
        {
            ConferenceDayId = input.ConferenceDayId;
            StartTime = input.StartTime;
            RoomId = input.RoomId;
            IsLocked = input.IsLocked;
        }
        else
        {
            UnplacedReason = input.UnplacedReason;
        }
    }

    private ScheduleItem()
    {
    }

    public Guid VersionId { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid? ConferenceDayId { get; private set; }
    public TimeOnly? StartTime { get; private set; }
    public Guid? RoomId { get; private set; }
    public bool IsLocked { get; private set; }
    public string? UnplacedReason { get; private set; }
    public bool IsPlaced => RoomId.HasValue;

    internal void Place(Guid conferenceDayId, TimeOnly startTime, Guid roomId)
    {
        ConferenceDayId = conferenceDayId;
        StartTime = startTime;
        RoomId = roomId;
        UnplacedReason = null;
    }

    internal void SetLocked(bool isLocked)
    {
        IsLocked = isLocked;
    }

    internal void Unplace(string? reason)
    {
        ConferenceDayId = null;
        StartTime = null;
        RoomId = null;
        IsLocked = false;
        UnplacedReason = reason;
    }
}
