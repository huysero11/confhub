using ConfHub.Domain.Common;

namespace ConfHub.Domain.Accounts.Events;

public sealed record AccountApproved(Guid UserId) : IDomainEvent;
