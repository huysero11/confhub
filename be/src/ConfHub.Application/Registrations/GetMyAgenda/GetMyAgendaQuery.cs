using MediatR;

namespace ConfHub.Application.Registrations.GetMyAgenda;

public sealed record GetMyAgendaQuery(Guid ConferenceId) : IRequest<MyAgendaResponse>;
