namespace ConfHub.Application.Schedules.PublishScheduleVersion;

// Giao diện báo "Đã công bố Bản 3. Email đang được gửi tới N người."
public sealed record PublishScheduleVersionResponse(
    Guid VersionId,
    string ConferenceStatus,
    int ChangedSessionCount,
    int RecipientCount);
