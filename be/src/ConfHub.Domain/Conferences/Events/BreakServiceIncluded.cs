using ConfHub.Domain.Common;

namespace ConfHub.Domain.Conferences.Events;

// Suất của khung nghỉ vừa trở thành "gồm trong vé" → phải cấp voucher cho người đã duyệt (BR94).
public sealed record BreakServiceIncluded(Guid ConferenceId, Guid BreakSlotId) : IDomainEvent;
