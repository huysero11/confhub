using MediatR;

namespace ConfHub.Application.TicketTypes.DeleteTicketType;

public sealed record DeleteTicketTypeCommand(Guid ConferenceId,
    Guid TicketTypeId) : IRequest;
