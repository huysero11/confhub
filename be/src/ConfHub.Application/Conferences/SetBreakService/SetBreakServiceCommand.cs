using MediatR;

namespace ConfHub.Application.Conferences.SetBreakService;

public sealed record SetBreakServiceCommand(
    Guid ConferenceId,
    Guid DayId,
    Guid BreakId,
    Guid ServiceItemId,
    bool IsServiceOptional) : IRequest;
