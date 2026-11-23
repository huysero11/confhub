using ConfHub.Domain.Common;

namespace ConfHub.Domain.Conferences;

public sealed class ConferenceDay : BaseEntity
{
    private readonly List<BreakSlot> _breaks = [];

    internal ConferenceDay(Guid conferenceId, DateOnly date, TimeRange hours)
    {
        Id = Guid.CreateVersion7();
        ConferenceId = conferenceId;
        Date = date;
        Hours = hours;
    }

    private ConferenceDay()
    {
    }

    public Guid ConferenceId { get; private set; }
    public DateOnly Date { get; private set; }
    public TimeRange Hours { get; private set; } = null!;
    public IReadOnlyCollection<BreakSlot> Breaks => _breaks.AsReadOnly();

    public BreakSlot? FindBreak(Guid breakId)
    {
        return _breaks.Find(breakSlot => breakSlot.Id == breakId);
    }

    // Khoảng liền dài nhất trong giờ của ngày mà không bị khung nghỉ cắt (BR30): đi qua các khung nghỉ theo
    // giờ bắt đầu, đo khoảng trống trước mỗi khung và khoảng còn lại sau khung cuối.
    public int LongestFreeMinutes()
    {
        var longestMinutes = 0;
        var freeStart = Hours.Start;
        foreach (var breakSlot in _breaks.OrderBy(breakSlot => breakSlot.Time.Start))
        {
            longestMinutes = Math.Max(longestMinutes, MinutesBetween(freeStart, breakSlot.Time.Start));
            if (breakSlot.Time.End > freeStart)
            {
                freeStart = breakSlot.Time.End;
            }
        }

        return Math.Max(longestMinutes, MinutesBetween(freeStart, Hours.End));
    }

    internal void Update(DateOnly date, TimeRange hours)
    {
        Date = date;
        Hours = hours;
    }

    internal BreakSlot AddBreak(string name, TimeRange time)
    {
        var breakSlot = new BreakSlot(Id, name, time);
        _breaks.Add(breakSlot);
        return breakSlot;
    }

    internal void RemoveBreak(BreakSlot breakSlot)
    {
        _breaks.Remove(breakSlot);
    }

    // Helper của LongestFreeMinutes (cùng lớp): TimeOnly trừ nhau sẽ quay vòng qua nửa đêm nếu end < start.
    private static int MinutesBetween(TimeOnly start, TimeOnly end)
    {
        if (end <= start)
        {
            return 0;
        }

        return (int)(end - start).TotalMinutes;
    }
}
