using MediatR;

namespace ConfHub.Application.Registrations.UpdateMyInterests;

public sealed record UpdateMyInterestsCommand(Guid ConferenceId, List<Guid> SessionIds) : IRequest;
