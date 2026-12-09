using ConfHub.Domain.Common;

namespace ConfHub.Domain.Schedules.Events;

// PreviousVersionId: bản đang công bố trước đó (null = công bố lần đầu) — để biết phiên nào đổi vị trí (BR75).
public sealed record SchedulePublished(Guid ConferenceId, Guid VersionId, Guid? PreviousVersionId) : IDomainEvent;
