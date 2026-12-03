namespace ConfHub.Application.Registrations;

public sealed record RegistrationListItemResponse(
    Guid Id,
    string FullName,
    string Email,
    string? Organization,
    Guid TicketTypeId,
    string Status,
    string DietType,
    List<string> Allergies,
    int InterestCount,
    DateTime CreatedAt,
    int? WaitlistPosition);
