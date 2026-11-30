using ConfHub.Application.Common;
using MediatR;

namespace ConfHub.Application.TicketTypes.CreateTicketType;

public sealed record CreateTicketTypeCommand(
    Guid ConferenceId,
    string NameVi,
    string NameEn,
    decimal Price,
    int Quota) : IRequest<CreatedIdResponse>;
