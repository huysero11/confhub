namespace ConfHub.Api.Controllers.Manage.Requests;

public sealed record TicketTypeRequest(
    string NameVi,
    string NameEn,
    decimal Price,
    int Quota);
