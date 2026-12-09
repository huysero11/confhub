using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules;

// Dữ liệu mới nhất của một lần công bố, đủ để tìm người nhận và dựng nội dung email (BR75).
public sealed record ScheduleEmailContext(
    ScheduleVersion Version,
    ScheduleVersion? PreviousVersion,
    Conference Conference,
    SchedulingInput Input,
    IReadOnlyList<ApprovedAttendee> ApprovedAttendees,
    PublishAudience Audience);
