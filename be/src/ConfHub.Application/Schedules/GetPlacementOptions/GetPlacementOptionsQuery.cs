using MediatR;

namespace ConfHub.Application.Schedules.GetPlacementOptions;

public sealed record GetPlacementOptionsQuery(Guid ConferenceId, Guid VersionId, Guid SessionId)
    : IRequest<PlacementOptionsResponse>;
