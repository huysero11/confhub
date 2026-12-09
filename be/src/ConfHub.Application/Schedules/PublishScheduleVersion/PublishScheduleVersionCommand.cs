using MediatR;

namespace ConfHub.Application.Schedules.PublishScheduleVersion;

public sealed record PublishScheduleVersionCommand(Guid ConferenceId, Guid VersionId) : IRequest<PublishScheduleVersionResponse>;
