using MediatR;

namespace ConfHub.Application.Schedules.GetScheduleVersion;

public sealed record GetScheduleVersionQuery(Guid ConferenceId, Guid VersionId) : IRequest<ScheduleVersionDetailResponse>;
