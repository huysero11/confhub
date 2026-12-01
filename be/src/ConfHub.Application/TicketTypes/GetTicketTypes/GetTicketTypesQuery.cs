using MediatR;

namespace ConfHub.Application.TicketTypes.GetTicketTypes;

public sealed record GetTicketTypesQuery(Guid ConferenceId) : IRequest<List<TicketTypeResponse>>;
