using ConfHub.Domain.Common;

namespace ConfHub.Domain.Conferences;

public sealed class BreakSlot : BaseEntity
{
    internal BreakSlot(Guid conferenceDayId, string name, TimeRange time)
    {
        Id = Guid.CreateVersion7();
        ConferenceDayId = conferenceDayId;
        Update(name, time);
    }

    private BreakSlot()
    {
    }

    public Guid ConferenceDayId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public TimeRange Time { get; private set; } = null!;

    // Suất phục vụ trong khung (G6); null = nghỉ không kèm dịch vụ.
    public Guid? ServiceItemId { get; private set; }

    // true: người tham dự tự chọn; false: gồm trong vé. Chỉ có nghĩa khi có suất.
    public bool IsServiceOptional { get; private set; }

    public bool IsIncludedInTicket => ServiceItemId is not null && !IsServiceOptional;
    public bool IsSelectable => ServiceItemId is not null && IsServiceOptional;

    internal void Update(string name, TimeRange time)
    {
        Name = name.Trim();
        Time = time;
    }

    internal void SetService(Guid serviceItemId, bool isServiceOptional)
    {
        ServiceItemId = serviceItemId;
        IsServiceOptional = isServiceOptional;
    }

    internal void RemoveService()
    {
        ServiceItemId = null;
        IsServiceOptional = false;
    }
}
