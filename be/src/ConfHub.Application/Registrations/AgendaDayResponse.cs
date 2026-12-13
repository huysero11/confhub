namespace ConfHub.Application.Registrations;

public sealed record AgendaDayResponse(DateOnly Date, List<AgendaItemResponse> Items);
