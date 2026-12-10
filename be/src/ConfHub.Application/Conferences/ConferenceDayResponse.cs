using ConfHub.Domain.Conferences;

namespace ConfHub.Application.Conferences;

public sealed record ConferenceDayResponse(
    Guid Id,
    DateOnly Date,
    TimeOnly StartTime,
    TimeOnly EndTime,
    List<BreakSlotResponse> Breaks,
    int AvailabilityCount,
    int PublishedSessionCount)
{
    public static ConferenceDayResponse FromConferenceDay(ConferenceDay day, int availabilityCount, int publishedSessionCount)
    {
        var breaks = new List<BreakSlotResponse>();
        foreach (var breakSlot in day.Breaks.OrderBy(breakSlot => breakSlot.Time.Start))
        {
            breaks.Add(BreakSlotResponse.FromBreakSlot(breakSlot));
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
