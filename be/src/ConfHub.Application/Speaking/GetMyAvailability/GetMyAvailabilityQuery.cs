using ConfHub.Application.Speakers;
using MediatR;

namespace ConfHub.Application.Speaking.GetMyAvailability;

public sealed record GetMyAvailabilityQuery(Guid ConferenceId) : IRequest<AvailabilityResponse>;
