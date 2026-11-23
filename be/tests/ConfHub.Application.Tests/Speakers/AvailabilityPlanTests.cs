using ConfHub.Application.Tests.Conferences;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Speakers;

namespace ConfHub.Application.Tests.Speakers;

public class AvailabilityPlanTests
{
    private readonly Guid _speakerId = Guid.NewGuid();

    // ---------- LỰA CHỌN → DÒNG ----------

    // BR37: đã khai thì luôn có dòng — mọi ngày "Cả ngày" lưu mỗi ngày 1 dòng bằng giờ ngày (khác với chưa khai).
    [Fact]
    public void EveryDayAllDayStoresOneRowPerDay()
    {
        var conference = ConferenceTestData.Create();
        var choices = Choices(conference, AvailabilityMode.AllDay, AvailabilityMode.AllDay);

        var availabilities = AvailabilityPlan.ToAvailabilities(conference.Days, _speakerId, choices);

        Assert.Equal(conference.Days.Count, availabilities.Count);
        foreach (var day in conference.Days)
        {
            var availability = Assert.Single(availabilities, candidate => candidate.ConferenceDayId == day.Id);
            Assert.Equal(day.Hours, availability.Time);
        }

        var described = AvailabilityPlan.Describe(conference.Days, availabilities);
        Assert.All(described, choice => Assert.Equal(AvailabilityMode.AllDay, choice.Mode));
    }

    // Trộn chế độ: cả ngày = 1 dòng bằng giờ ngày; không tham gia = 0 dòng; khung giờ = mỗi khoảng 1 dòng.
    [Fact]
    public void MixedChoicesBecomeRows()
    {
        var conference = ConferenceTestData.Create(3);
        var days = SortedDays(conference);
        var choices = new List<DayAvailabilityChoice>
        {
            new(days[0].Id, AvailabilityMode.AllDay, []),
            new(days[1].Id, AvailabilityMode.Unavailable, []),
            new(days[2].Id, AvailabilityMode.Ranges, [Range(9, 0, 10, 0), Range(10, 0, 11, 30)])
        };

        var availabilities = AvailabilityPlan.ToAvailabilities(conference.Days, _speakerId, choices);

        Assert.Equal(3, availabilities.Count);
        Assert.All(availabilities, availability => Assert.Equal(_speakerId, availability.SpeakerId));
        Assert.Contains(availabilities, availability => availability.ConferenceDayId == days[0].Id && availability.Time == days[0].Hours);
        Assert.DoesNotContain(availabilities, availability => availability.ConferenceDayId == days[1].Id);
        Assert.Contains(availabilities, availability => availability.ConferenceDayId == days[2].Id && availability.Time == Range(10, 0, 11, 30));
    }

    // BR38: các khoảng cùng ngày không được chồng nhau.
    [Fact]
    public void OverlappingRangesAreRejected()
    {
        var conference = ConferenceTestData.Create(1);
        var dayId = conference.Days.First().Id;
        var choices = new List<DayAvailabilityChoice>
        {
            new(dayId, AvailabilityMode.Ranges, [Range(9, 0, 10, 30), Range(10, 0, 11, 0)])
        };

        var exception = Assert.Throws<DomainException>(() => AvailabilityPlan.ToAvailabilities(conference.Days, _speakerId, choices));
        Assert.Equal(ConferenceErrorCodes.AvailabilityOverlap, exception.Code);
    }

    // BR38: mọi ngày "Không tham gia" bị cấm (sẽ thành chưa khai = rảnh mọi lúc).
    [Fact]
    public void EveryDayUnavailableIsRejected()
    {
        var conference = ConferenceTestData.Create();
        var choices = Choices(conference, AvailabilityMode.Unavailable, AvailabilityMode.Unavailable);

        var exception = Assert.Throws<DomainException>(() => AvailabilityPlan.ToAvailabilities(conference.Days, _speakerId, choices));
        Assert.Equal(ConferenceErrorCodes.NoAvailability, exception.Code);
    }

    // ---------- DÒNG → LỰA CHỌN ----------

    // Chưa có dòng nào: mọi ngày "Cả ngày".
    [Fact]
    public void NoRowsDescribeEveryDayAsAllDay()
    {
        var conference = ConferenceTestData.Create();

        var choices = AvailabilityPlan.Describe(conference.Days, []);

        Assert.All(choices, choice => Assert.Equal(AvailabilityMode.AllDay, choice.Mode));
        Assert.Equal(2, choices.Count);
    }

    // Đã khai: ngày không dòng = không tham gia; 1 dòng bằng giờ ngày = cả ngày; còn lại = khung giờ (sắp theo giờ).
    [Fact]
    public void StoredRowsDescribeEachDay()
    {
        var conference = ConferenceTestData.Create(3);
        var days = SortedDays(conference);
        var availabilities = new List<SpeakerAvailability>
        {
            SpeakerAvailability.Create(days[0].Id, _speakerId, days[0].Hours),
            SpeakerAvailability.Create(days[2].Id, _speakerId, Range(14, 0, 15, 0)),
            SpeakerAvailability.Create(days[2].Id, _speakerId, Range(9, 0, 10, 0))
        };

        var choices = AvailabilityPlan.Describe(conference.Days, availabilities);

        Assert.Equal(AvailabilityMode.AllDay, choices[0].Mode);
        Assert.Equal(AvailabilityMode.Unavailable, choices[1].Mode);
        Assert.Equal(AvailabilityMode.Ranges, choices[2].Mode);
        Assert.Equal([Range(9, 0, 10, 0), Range(14, 0, 15, 0)], choices[2].Ranges);
        Assert.Equal(540, AvailabilityPlan.LongestRangeMinutes(availabilities));
    }

    // ---------- HELPER ----------
    private static List<ConferenceDay> SortedDays(Conference conference)
    {
        return conference.Days.OrderBy(day => day.Date).ToList();
    }

    private static List<DayAvailabilityChoice> Choices(Conference conference, params AvailabilityMode[] modes)
    {
        var days = SortedDays(conference);
        var choices = new List<DayAvailabilityChoice>();
        for (var index = 0; index < days.Count; index++)
        {
            choices.Add(new DayAvailabilityChoice(days[index].Id, modes[index], []));
        }

        return choices;
    }

    private static TimeRange Range(int startHour, int startMinute, int endHour, int endMinute)
    {
        return TimeRange.Create(new TimeOnly(startHour, startMinute), new TimeOnly(endHour, endMinute));
    }
}
