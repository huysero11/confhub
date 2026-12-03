using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations;

public sealed record TicketTypeStatusRow(Guid TicketTypeId, RegistrationStatus Status);
