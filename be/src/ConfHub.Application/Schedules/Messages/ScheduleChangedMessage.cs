namespace ConfHub.Application.Schedules.Messages;

// Sự kiện nghiệp vụ nhiều bên nghe (PROJECT.md mục 8): G5 gửi email lịch; G6 tính lại đơn hàng thuê (T6.4).
// PreviousVersionId: bản đang công bố trước đó, null = công bố lần đầu.
public sealed record ScheduleChangedMessage(Guid ConferenceId, Guid VersionId, Guid? PreviousVersionId);
