using MediatR;

namespace ConfHub.Application.Schedules.FailScheduleRun;

public sealed record FailScheduleRunCommand(Guid VersionId) : IRequest;
