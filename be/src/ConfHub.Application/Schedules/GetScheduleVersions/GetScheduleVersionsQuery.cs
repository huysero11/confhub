using MediatR;

namespace ConfHub.Application.Schedules.GetScheduleVersions;

public sealed record GetScheduleVersionsQuery(Guid ConferenceId) : IRequest<ScheduleVersionListResponse>;
