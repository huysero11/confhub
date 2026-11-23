using ConfHub.Domain.Common;

namespace ConfHub.Application.Tests.Conferences;

public class LongestFreeMinutesTests
{
    // Không khung nghỉ: cả ngày 08:00–17:00 là một khoảng liền.
    [Fact]
    public void DayWithoutBreaksIsOneFreeRange()
    {
        var conference = ConferenceTestData.Create(1);

        Assert.Equal(540, conference.LongestFreeMinutes());
    }

    // Nghỉ trưa 11:30–13:00: 08:00–11:30 (210') và 13:00–17:00 (240').
    [Fact]
    public void BreakSplitsTheDay()
    {
        var conference = ConferenceTestData.Create(1);
        var dayId = conference.Days.First().Id;
        conference.AddBreak(dayId, "Nghỉ trưa", Range(11, 30, 13, 0));

        Assert.Equal(240, conference.LongestFreeMinutes());
    }

    // Khung nghỉ sát đầu / cuối ngày và hai khung chạm nhau không tạo khoảng 0 phút sai.
    [Fact]
    public void BreaksAtEdgesAndTouchingBreaksAreHandled()
    {
        var conference = ConferenceTestData.Create(1);
        var dayId = conference.Days.First().Id;
        conference.AddBreak(dayId, "Đón khách", Range(8, 0, 9, 0));
        conference.AddBreak(dayId, "Trà", Range(10, 0, 10, 30));
        conference.AddBreak(dayId, "Trưa", Range(10, 30, 13, 0));
        conference.AddBreak(dayId, "Bế mạc", Range(16, 0, 17, 0));

        Assert.Equal(180, conference.LongestFreeMinutes());
    }

    // Hội nghị lấy khoảng dài nhất qua mọi ngày.
    [Fact]
    public void ConferenceTakesTheLongestDay()
    {
        var conference = ConferenceTestData.Create(2);
        var firstDayId = conference.Days.First().Id;
        conference.AddBreak(firstDayId, "Trưa", Range(12, 0, 13, 0));

        Assert.Equal(540, conference.LongestFreeMinutes());
    }

    private static TimeRange Range(int startHour, int startMinute, int endHour, int endMinute)
    {
        return TimeRange.Create(new TimeOnly(startHour, startMinute), new TimeOnly(endHour, endMinute));
    }
}
