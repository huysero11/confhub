namespace ConfHub.Application.TicketTypes;

public sealed record TicketTypeResponse(
    Guid Id,
    string NameVi,
    string NameEn,
    decimal Price,
    int Quota,
    int HeldCount);
