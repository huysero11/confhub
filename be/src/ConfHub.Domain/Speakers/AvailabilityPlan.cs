using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;

namespace ConfHub.Domain.Speakers;

// Đổi qua lại giữa "lựa chọn từng ngày" (giao diện) và các dòng SpeakerAvailability (CSDL) — BR37, BR38.
// Chưa có dòng nào = chưa khai = rảnh mọi lúc; đã khai thì luôn có dòng, ngày không có dòng = không tham gia.
public static class AvailabilityPlan
{
    // Application đã kiểm mỗi ngày có đúng một lựa chọn và mọi khoảng nằm trong giờ ngày (sai → 400).
    public static List<SpeakerAvailability> ToAvailabilities(
        IReadOnlyCollection<ConferenceDay> days,
        Guid speakerId,
        IReadOnlyCollection<DayAvailabilityChoice> choices)
    {
        if (choices.Count != days.Count)
        {
            throw new InvalidOperationException("Every conference day needs exactly one choice.");
        }

        var availabilities = new List<SpeakerAvailability>();
        var isEveryDayUnavailable = true;
        foreach (var day in days)
        {
            var choice = FindChoice(choices, day.Id);
            if (choice.Mode == AvailabilityMode.AllDay)
            {
                isEveryDayUnavailable = false;
                availabilities.Add(SpeakerAvailability.Create(day.Id, speakerId, day.Hours));
            }
            else if (choice.Mode == AvailabilityMode.Ranges)
            {
                isEveryDayUnavailable = false;
                EnsureRangesFit(day, choice.Ranges);
                foreach (var range in choice.Ranges)
                {
                    availabilities.Add(SpeakerAvailability.Create(day.Id, speakerId, range));
                }
            }
        }

        // Mọi ngày "Không tham gia" sẽ thành 0 dòng = rảnh mọi lúc → cấm; không tham gia được thì từ chối lời mời.
        if (isEveryDayUnavailable)
        {
            throw new DomainException(ConferenceErrorCodes.NoAvailability, "At least one day must be available.");
        }

        return availabilities;
    }

    // Ngược lại ToAvailabilities: suy lựa chọn từng ngày (theo thứ tự ngày) từ các dòng đã lưu.
    public static List<DayAvailabilityChoice> Describe(
        IReadOnlyCollection<ConferenceDay> days,
        IReadOnlyCollection<SpeakerAvailability> availabilities)
    {
        var isDeclared = availabilities.Count > 0;
        var choices = new List<DayAvailabilityChoice>();
        foreach (var day in days.OrderBy(day => day.Date))
        {
            var ranges = new List<TimeRange>();
            foreach (var availability in availabilities.OrderBy(availability => availability.Time.Start))
            {
                if (availability.ConferenceDayId == day.Id)
                {
                    ranges.Add(availability.Time);
                }
            }

            if (!isDeclared || (ranges.Count == 1 && ranges[0] == day.Hours))
            {
                choices.Add(new DayAvailabilityChoice(day.Id, AvailabilityMode.AllDay, []));
            }
            else if (ranges.Count == 0) // khai rồi nhưng ở ngày hiện tại thì không có gì, tức là không rảnh hôm đó
            {
                choices.Add(new DayAvailabilityChoice(day.Id, AvailabilityMode.Unavailable, []));
            }
            else
            {
                choices.Add(new DayAvailabilityChoice(day.Id, AvailabilityMode.Ranges, ranges));
            }
        }

        return choices;
    }

    public static int LongestRangeMinutes(IReadOnlyCollection<SpeakerAvailability> availabilities)
    {
        var longestMinutes = 0;
        foreach (var availability in availabilities)
        {
            longestMinutes = Math.Max(longestMinutes, availability.Time.DurationMinutes);
        }

        return longestMinutes;
    }

    // Helper của ToAvailabilities (cùng lớp): Lấy lựa chọn của ngày.
    private static DayAvailabilityChoice FindChoice(IReadOnlyCollection<DayAvailabilityChoice> choices, Guid dayId)
    {
        foreach (var choice in choices)
        {
            if (choice.DayId == dayId)
            {
                return choice;
            }
        }

        throw new InvalidOperationException("Every conference day needs exactly one choice.");
    }

    // Helper của ToAvailabilities (cùng lớp): Khoảng phải nằm trong giờ ngày; các khoảng cùng ngày được chạm đầu mút
    // nhưng không chồng nhau.
    private static void EnsureRangesFit(ConferenceDay day, IReadOnlyList<TimeRange> ranges)
    {
        for (var index = 0; index < ranges.Count; index++)
        {
            if (!day.Hours.Contains(ranges[index]))
            {
                throw new InvalidOperationException("Availability ranges must be inside the day hours.");
            }

            for (var otherIndex = index + 1; otherIndex < ranges.Count; otherIndex++)
            {
                if (ranges[index].Overlaps(ranges[otherIndex]))
                {
                    throw new DomainException(ConferenceErrorCodes.AvailabilityOverlap, "Availability ranges must not overlap.");
                }
            }
        }
    }
}
