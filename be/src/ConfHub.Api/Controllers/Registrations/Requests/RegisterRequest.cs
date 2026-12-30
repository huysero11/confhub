namespace ConfHub.Api.Controllers.Registrations.Requests;

public sealed record RegisterRequest(
    Guid TicketTypeId,
    string DietType,
    List<string>? Allergies,
    List<Guid>? SessionIds,
    List<Guid>? OptionalBreakIds);
