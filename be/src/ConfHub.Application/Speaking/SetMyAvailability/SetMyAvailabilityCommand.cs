using ConfHub.Application.Speakers;
using MediatR;

namespace ConfHub.Application.Speaking.SetMyAvailability;

public sealed record SetMyAvailabilityCommand(Guid ConferenceId, List<DayAvailabilityInput> Days) : IRequest<AvailabilityResponse>;
