namespace ConfHub.Application.Schedules.Messages;

// Một message cho mỗi người nhận: một email lỗi chỉ thử lại email đó, không gửi trùng cho người khác.
public sealed record SendScheduleEmailMessage(Guid VersionId, Guid? PreviousVersionId, Guid UserId);
