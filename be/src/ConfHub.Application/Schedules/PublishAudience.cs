namespace ConfHub.Application.Schedules;

// IsFirstPublish: chưa có bản nào công bố trước đó. ChangedSessionIds rỗng khi công bố lần đầu.
public sealed record PublishAudience(bool IsFirstPublish, HashSet<Guid> ChangedSessionIds, HashSet<Guid> RecipientUserIds);
