using MediatR;

namespace ConfHub.Application.Schedules.SendScheduleEmail;

public sealed record SendScheduleEmailCommand(Guid VersionId, Guid? PreviousVersionId, Guid UserId) : IRequest;
