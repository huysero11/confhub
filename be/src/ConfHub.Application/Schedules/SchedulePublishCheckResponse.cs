namespace ConfHub.Application.Schedules;

// Phần kiểm tra trong hộp xác nhận công bố (UC17 bước 2); công bố được khi UnplacedCount = 0 và ViolationCount = 0.
public sealed record SchedulePublishCheckResponse(
    int UnplacedCount,
    int ViolationCount,
    bool IsFirstPublish,
    int ChangedSessionCount,
    int RecipientCount);
