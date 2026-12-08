using ConfHub.Domain.Common;

namespace ConfHub.Domain.Schedules;

public sealed class ScheduleVersion : BaseEntity, IAggregateRoot
{
    public const int MaxDrafts = 10;
    private readonly List<ScheduleItem> _items = [];

    private ScheduleVersion()
    {
    }

    // Quá thời gian này job chưa báo xong thì coi như lỗi — máy chủ khởi động lại giữa chừng (BR65).
    public static TimeSpan RunTimeout { get; } = TimeSpan.FromMinutes(10);

    public Guid ConferenceId { get; private set; }
    public int Number { get; private set; }
    public Guid? BaseVersionId { get; private set; }
    public ScheduleMethod Method { get; private set; }
    public double ConflictWeight { get; private set; }
    public double LoadWeight { get; private set; }
    public double WasteWeight { get; private set; }
    public ScheduleVersionStatus Status { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public int? DurationMs { get; private set; }
    public int? ConflictCount { get; private set; }
    public double? LoadStdDev { get; private set; }
    public int? WastedSeats { get; private set; }
    public double? Objective { get; private set; }
    public ScheduleWeights Weights => new(ConflictWeight, LoadWeight, WasteWeight);
    public IReadOnlyCollection<ScheduleItem> Items => _items.AsReadOnly();

    public static ScheduleVersion StartRun(Guid conferenceId, int number, ScheduleMethod method, ScheduleWeights weights)
    {
        return new ScheduleVersion
        {
            Id = Guid.CreateVersion7(),
            ConferenceId = conferenceId,
            Number = number,
            Method = method,
            ConflictWeight = weights.Conflict,
            LoadWeight = weights.Load,
            WasteWeight = weights.Waste,
            Status = ScheduleVersionStatus.Running
        };
    }

    // BR65: bản Running quá RunTimeout được coi là Failed ở mọi chỗ đọc (như BR42 của hội nghị).
    // Danh sách bản đọc bằng phép chiếu SQL (không tải entity) nên cần cả bản static.
    public static ScheduleVersionStatus EffectiveStatus(ScheduleVersionStatus status, DateTime createdAtUtc, DateTime nowUtc)
    {
        if (status == ScheduleVersionStatus.Running && nowUtc - createdAtUtc >= RunTimeout)
        {
            return ScheduleVersionStatus.Failed;
        }

        return status;
    }

    // ---------- CHẠY ----------
    public ScheduleVersionStatus GetStatus(DateTime nowUtc)
    {
        return EffectiveStatus(Status, CreatedAt, nowUtc);
    }

    public void Complete(IEnumerable<ScheduleItemInput> items, ScheduleScore score, int durationMs)
    {
        EnsureRunning();

        _items.Clear();
        foreach (var item in items)
        {
            _items.Add(new ScheduleItem(Id, item));
        }

        DurationMs = durationMs;
        ConflictCount = score.ConflictCount;
        LoadStdDev = score.LoadStdDev;
        WastedSeats = score.WastedSeats;
        Objective = score.Objective;
        Status = ScheduleVersionStatus.Draft;
    }

    public void MarkFailed()
    {
        EnsureRunning();
        Status = ScheduleVersionStatus.Failed;
    }

    // ---------- XÓA BẢN ----------
    public void EnsureDeletable(DateTime nowUtc)
    {
        var status = GetStatus(nowUtc);
        if (status != ScheduleVersionStatus.Draft && status != ScheduleVersionStatus.Failed)
        {
            throw new DomainException(ScheduleErrorCodes.VersionNotDeletable, "Only draft or failed versions can be deleted.");
        }
    }

    // Bản gốc của lần xếp lại bị xóa → bản này không còn gì để so số phiên bị dời.
    public void DetachBase()
    {
        BaseVersionId = null;
    }

    // ---------- DỮ LIỆU G3 ĐỔI (BR78) ----------
    public void UnplaceRoom(Guid roomId, string reason)
    {
        foreach (var item in _items)
        {
            if (item.RoomId == roomId)
            {
                item.Unplace(reason);
            }
        }
    }

    public void UnplaceDay(Guid conferenceDayId, string reason)
    {
        foreach (var item in _items)
        {
            if (item.ConferenceDayId == conferenceDayId)
            {
                item.Unplace(reason);
            }
        }
    }

    // Job chỉ ghi kết quả vào bản đang chạy; gọi sai trạng thái là lỗi lập trình, không phải lỗi người dùng.
    private void EnsureRunning()
    {
        if (Status != ScheduleVersionStatus.Running)
        {
            throw new InvalidOperationException("Only a running version can receive a run result.");
        }
    }
}
