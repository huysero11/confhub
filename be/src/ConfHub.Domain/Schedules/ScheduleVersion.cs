using ConfHub.Domain.Common;
using ConfHub.Domain.Schedules.Events;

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

    // BR79: bản xếp lại chép mọi vị trí của bản gốc kèm cờ ghim BTC vừa chọn, trọng số giữ như bản gốc.
    // Job đọc lịch gốc từ chính bản này nên bản gốc (nháp) bị xóa lúc đang chờ hàng đợi vẫn chạy được.
    public static ScheduleVersion StartReschedule(
        Guid conferenceId,
        int number,
        ScheduleVersion baseVersion,
        IReadOnlySet<Guid> lockedSessionIds)
    {
        var version = StartRun(conferenceId, number, ScheduleMethod.Reschedule, baseVersion.Weights);
        version.BaseVersionId = baseVersion.Id;
        foreach (var baseItem in baseVersion._items)
        {
            var copiedItem = new ScheduleItemInput(
                baseItem.SessionId,
                baseItem.ConferenceDayId,
                baseItem.StartTime,
                baseItem.RoomId,
                baseItem.UnplacedReason,
                lockedSessionIds.Contains(baseItem.SessionId));
            version._items.Add(new ScheduleItem(version.Id, copiedItem));
        }

        return version;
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

    /*
        ScheduleVersion.Complete là hàm chốt kết quả khi thuật toán chạy xong.
        Nó nhận kết quả từ job nền rồi lưu vào bản lịch, đổi bản từ Running thành Draft.
    */
    public void Complete(IEnumerable<ScheduleItemInput> items, ScheduleScore score, int durationMs)
    {
        EnsureRunning();

        _items.Clear();
        foreach (var item in items)
        {
            _items.Add(new ScheduleItem(Id, item));
        }

        DurationMs = durationMs;
        UpdateScore(score);
        Status = ScheduleVersionStatus.Draft;
    }

    public void MarkFailed()
    {
        EnsureRunning();
        Status = ScheduleVersionStatus.Failed;
    }

    // ---------- CHỈNH TAY (BR69–BR72) ----------
    public void EnsureEditable(DateTime nowUtc)
    {
        if (GetStatus(nowUtc) != ScheduleVersionStatus.Draft)
        {
            throw new DomainException(ScheduleErrorCodes.ScheduleNotEditable, "Only a draft version can be changed.");
        }
    }

    public ScheduleItem? FindScheduleItem(Guid sessionId)
    {
        return _items.Find(item => item.SessionId == sessionId);
    }

    // Phiên thêm sau lần chạy chưa có dòng trong bản → thêm dòng mới. Đổi chỗ phiên đang ghim vẫn giữ ghim.
    public void PlaceSession(Guid sessionId, Guid conferenceDayId, TimeOnly startTime, Guid roomId)
    {
        var item = FindScheduleItem(sessionId);
        if (item is null)
        {
            _items.Add(new ScheduleItem(Id, new ScheduleItemInput(sessionId, conferenceDayId, startTime, roomId, null)));
            return;
        }

        item.Place(conferenceDayId, startTime, roomId);
    }

    // BTC tự bỏ xếp → không ghi lý do (BR72).
    public void UnplaceSession(Guid sessionId)
    {
        FindScheduleItem(sessionId)?.Unplace(null);
    }

    public void SetLocked(Guid sessionId, bool isLocked)
    {
        var item = FindScheduleItem(sessionId);
        if (isLocked && (item is null || !item.IsPlaced))
        {
            throw new DomainException(ScheduleErrorCodes.SessionNotPlaced, "Only a placed session can be locked.");
        }

        item?.SetLocked(isLocked);
    }

    // Chỉ số lưu trong bản = lần lưu gần nhất (sau khi chạy hoặc chỉnh tay — BR68).
    public void UpdateScore(ScheduleScore score)
    {
        ConflictCount = score.ConflictCount;
        LoadStdDev = score.LoadStdDev;
        WastedSeats = score.WastedSeats;
        Objective = score.Objective;
    }

    // ---------- CÔNG BỐ (BR74) ----------
    public void Publish(DateTime nowUtc, Guid? previousVersionId)
    {
        EnsureEditable(nowUtc);
        Status = ScheduleVersionStatus.Published;
        PublishedAt = nowUtc;
        AddDomainEvent(new SchedulePublished(ConferenceId, Id, previousVersionId));
    }

    public void Supersede()
    {
        if (Status != ScheduleVersionStatus.Published)
        {
            throw new InvalidOperationException("Only the published version can be superseded.");
        }

        Status = ScheduleVersionStatus.Superseded;
    }

    // ---------- XẾP LẠI (BR79) ----------
    // Xếp lại cần một lịch có vị trí để giữ: bản đang chạy / lỗi chưa có lịch, bản mọi phiên chưa xếp không có gì để giữ.
    public void EnsureUsableAsBase(DateTime nowUtc)
    {
        var status = GetStatus(nowUtc);
        var hasPlacedItem = false;
        foreach (var item in _items)
        {
            if (item.IsPlaced)
            {
                hasPlacedItem = true;
                break;
            }
        }

        if (status == ScheduleVersionStatus.Running || status == ScheduleVersionStatus.Failed || !hasPlacedItem)
        {
            throw new DomainException(ScheduleErrorCodes.InvalidBaseVersion, "Reschedule needs a version that has placements.");
        }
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
