using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Conferences;
using ConfHub.Application.Speakers.Specifications;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using ConfHub.Domain.Speakers;
using FluentValidation;
using FluentValidation.Results;

namespace ConfHub.Application.Speakers;

// Phần chung của 4 endpoint giờ rảnh (BTC sửa thay và diễn giả tự khai): handler kiểm quyền xong mới gọi.
// conference phải được nạp kèm ngày + khung nghỉ; conferenceSessions là mọi phiên của hội nghị (kèm lời mời).
public sealed class SpeakerAvailabilityService(IRepository<SpeakerAvailability> availabilityRepository)
{
    public static AvailabilityResponse BuildResponse(
        Conference conference,
        IReadOnlyCollection<SpeakerAvailability> availabilities,
        IEnumerable<Session> conferenceSessions,
        Guid speakerId)
    {
        var days = new List<AvailabilityDayResponse>();
        foreach (var choice in AvailabilityPlan.Describe(conference.Days, availabilities))
        {
            var day = conference.FindDay(choice.DayId) ?? throw new InvalidOperationException("Day must exist in the conference.");
            var breaks = new List<BreakSlotResponse>();
            foreach (var breakSlot in day.Breaks.OrderBy(breakSlot => breakSlot.Time.Start))
            {
                breaks.Add(BreakSlotResponse.FromBreakSlot(breakSlot));
            }

            var ranges = new List<TimeRangeResponse>();
            foreach (var range in choice.Ranges)
            {
                ranges.Add(new TimeRangeResponse(range.Start, range.End));
            }

            days.Add(new AvailabilityDayResponse(
                day.Id,
                day.Date,
                day.Hours.Start,
                day.Hours.End,
                breaks,
                choice.Mode.ToString(),
                ranges));
        }

        var warnings = new List<string>();
        if (HasRangeShorterThanAcceptedSession(availabilities, conferenceSessions, speakerId))
        {
            warnings.Add(WarningCodes.NoRangeLongEnough);
        }

        return new AvailabilityResponse(availabilities.Count > 0, days, warnings);
    }

    public static List<Guid> GetDayIds(Conference conference)
    {
        var dayIds = new List<Guid>();
        foreach (var day in conference.Days)
        {
            dayIds.Add(day.Id);
        }

        return dayIds;
    }

    public async Task<AvailabilityResponse> GetAsync(
        Conference conference,
        IEnumerable<Session> conferenceSessions,
        Guid speakerId,
        CancellationToken cancellationToken)
    {
        var availabilities = await availabilityRepository.ListAsync(
            new AvailabilitiesBySpeakerSpec(speakerId, GetDayIds(conference)), cancellationToken);
        return BuildResponse(conference, availabilities, conferenceSessions, speakerId);
    }

    // BR39: thay cả bộ giờ rảnh của người đó trong hội nghị bằng một lần lưu.
    public async Task<AvailabilityResponse> SetAsync(
        Conference conference,
        IEnumerable<Session> conferenceSessions,
        Guid speakerId,
        List<DayAvailabilityInput> days,
        CancellationToken cancellationToken)
    {
        var choices = ToChoices(conference, days);
        var newAvailabilities = AvailabilityPlan.ToAvailabilities(conference.Days, speakerId, choices);
        var oldAvailabilities = await availabilityRepository.ListAsync(
            new AvailabilitiesBySpeakerSpec(speakerId, GetDayIds(conference)), cancellationToken);

        await availabilityRepository.ReplaceRangeAsync(oldAvailabilities, newAvailabilities, cancellationToken);
        return BuildResponse(conference, newAvailabilities, conferenceSessions, speakerId);
    }

    // Helper của BuildResponse (cùng lớp): BR40 — đã khai mà khoảng rảnh dài nhất ngắn hơn một phiên đã nhận lời.
    // Chưa khai = rảnh mọi lúc, giới hạn do độ dài ngày đã có cảnh báo NoSlotLongEnough của phiên.
    private static bool HasRangeShorterThanAcceptedSession(
        IReadOnlyCollection<SpeakerAvailability> availabilities,
        IEnumerable<Session> conferenceSessions,
        Guid speakerId)
    {
        if (availabilities.Count == 0)
        {
            return false;
        }

        var longestRangeMinutes = AvailabilityPlan.LongestRangeMinutes(availabilities);
        foreach (var session in conferenceSessions)
        {
            var sessionSpeaker = session.FindSessionSpeaker(speakerId);
            var isAccepted = sessionSpeaker is not null && sessionSpeaker.InvitationStatus == InvitationStatus.Accepted;
            if (isAccepted && session.DurationMinutes > longestRangeMinutes)
            {
                return true;
            }
        }

        return false;
    }

    // Helper của SetAsync (cùng lớp): Kiểm request theo dữ liệu hội nghị (validator không có dữ liệu này) — sai
    // trả 400 như lỗi nhập: phải có đúng mỗi ngày của hội nghị một lần, khoảng nằm trong giờ của ngày.
    private static List<DayAvailabilityChoice> ToChoices(Conference conference, List<DayAvailabilityInput> days)
    {
        var failures = new List<ValidationFailure>();
        var choices = new List<DayAvailabilityChoice>();
        if (days.Count != conference.Days.Count)
        {
            failures.Add(CreateFailure("Days", ConferenceErrorCodes.DaysMismatch, "Every conference day must be sent once."));
        }

        for (var dayIndex = 0; dayIndex < days.Count; dayIndex++)
        {
            var input = days[dayIndex];
            var day = conference.FindDay(input.DayId);
            if (day is null)
            {
                failures.Add(CreateFailure($"Days[{dayIndex}].DayId", ConferenceErrorCodes.DaysMismatch, "The day does not belong to this conference."));
                continue;
            }

            var ranges = new List<TimeRange>();
            for (var rangeIndex = 0; rangeIndex < input.Ranges.Count; rangeIndex++)
            {
                var range = TimeRange.Create(input.Ranges[rangeIndex].StartTime, input.Ranges[rangeIndex].EndTime);
                if (!day.Hours.Contains(range))
                {
                    failures.Add(CreateFailure($"Days[{dayIndex}].Ranges[{rangeIndex}]", ConferenceErrorCodes.RangeOutsideDay, "The range must be inside the day hours."));
                }

                ranges.Add(range);
            }

            choices.Add(new DayAvailabilityChoice(day.Id, Enum.Parse<AvailabilityMode>(input.Mode), ranges));
        }

        if (failures.Count != 0)
        {
            throw new ValidationException(failures);
        }

        return choices;
    }

    // Helper của ToChoices (cùng lớp): Lỗi theo trường, cùng dạng lỗi của validator.
    private static ValidationFailure CreateFailure(string propertyName, string errorCode, string message)
    {
        return new ValidationFailure(propertyName, message) { ErrorCode = errorCode };
    }
}
