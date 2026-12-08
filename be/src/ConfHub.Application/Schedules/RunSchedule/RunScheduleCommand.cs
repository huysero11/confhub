using ConfHub.Domain.Schedules;
using MediatR;

namespace ConfHub.Application.Schedules.RunSchedule;

public sealed record RunScheduleCommand(
    Guid ConferenceId,
    string? Method,
    ScheduleWeights? Weights) : IRequest<RunScheduleResponse>;
