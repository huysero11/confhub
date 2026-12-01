using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations;

public sealed record RegistrationRow(
    Guid Id,
    string FullName,
    string Email,
    string? Organization,
    Guid TicketTypeId,
    RegistrationStatus Status,
    DietType DietType,
    Allergies Allergies,
    int InterestCount,
    DateTime CreatedAt);
