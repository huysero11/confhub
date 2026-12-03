using ConfHub.Domain.Common;

namespace ConfHub.Domain.Registrations.Events;

public sealed record RegistrationRejected(Guid RegistrationId) : IDomainEvent;
