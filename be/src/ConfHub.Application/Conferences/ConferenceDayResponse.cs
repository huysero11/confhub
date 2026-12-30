using ConfHub.Domain.Conferences;

namespace ConfHub.Application.Conferences;

public sealed record ConferenceDayResponse(
    Guid Id,
    DateOnly Date,
    TimeOnly StartTime,
    TimeOnly EndTime,
    List<ConferenceBreakResponse> Breaks,
    int AvailabilityCount,
    int PublishedSessionCount)
{
    // voucherCounts: số voucher theo Id khung nghỉ (BR94: giao diện báo trước khi gỡ suất, xóa khung, xóa ngày).
    public static ConferenceDayResponse FromConferenceDay(
        ConferenceDay day,
        int availabilityCount,
        int publishedSessionCount,
        Dictionary<Guid, int> voucherCounts)
    {
        var breaks = new List<ConferenceBreakResponse>();
        foreach (var breakSlot in day.Breaks.OrderBy(breakSlot => breakSlot.Time.Start))
        {
            voucherCounts.TryGetValue(breakSlot.Id, out var voucherCount);
            breaks.Add(ConferenceBreakResponse.FromBreakSlot(breakSlot, voucherCount));
        }

        return new ConferenceDayResponse(
            day.Id,
            day.Date,
            day.Hours.Start,
            day.Hours.End,
            breaks,
            availabilityCount,
            publishedSessionCount);
    }
}
