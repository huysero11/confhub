namespace ConfHub.Application.PublicConferences;

public sealed record PublicTicketTypeResponse(Guid Id, string NameVi, string NameEn, decimal Price, int Remaining, int WaitlistCount);
