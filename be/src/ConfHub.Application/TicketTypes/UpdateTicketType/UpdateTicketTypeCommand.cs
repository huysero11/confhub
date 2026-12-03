using MediatR;

namespace ConfHub.Application.TicketTypes.UpdateTicketType;

public sealed record UpdateTicketTypeCommand(Guid ConferenceId,
    Guid TicketTypeId,
    string NameVi,
    string NameEn,
    decimal Price,
    int Quota) : IRequest<TicketTypeUpdateResponse>;
