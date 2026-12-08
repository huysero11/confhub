using MediatR;

namespace ConfHub.Application.Schedules.DeleteScheduleVersion;

public sealed record DeleteScheduleVersionCommand(Guid ConferenceId, Guid VersionId) : IRequest;
