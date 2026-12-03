using ConfHub.Domain.Common;

namespace ConfHub.Domain.Registrations.Events;

public sealed record RegistrationApproved(Guid RegistrationId) : IDomainEvent;
