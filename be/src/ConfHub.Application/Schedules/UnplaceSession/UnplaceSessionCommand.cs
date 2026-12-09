using MediatR;

namespace ConfHub.Application.Schedules.UnplaceSession;

public sealed record UnplaceSessionCommand(Guid ConferenceId, Guid VersionId, Guid SessionId)
    : IRequest<ScheduleVersionDetailResponse>;
