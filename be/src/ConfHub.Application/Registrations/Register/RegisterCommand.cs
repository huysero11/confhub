using MediatR;

namespace ConfHub.Application.Registrations.Register;

public sealed record RegisterCommand(Guid ConferenceId,
    Guid TicketTypeId,
    string DietType,
    List<string> Allergies,
    List<Guid> SessionIds,
    List<Guid> OptionalBreakIds) : IRequest<RegisterResponse>;
