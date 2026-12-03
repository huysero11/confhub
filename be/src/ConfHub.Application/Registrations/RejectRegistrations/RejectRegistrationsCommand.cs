using MediatR;

namespace ConfHub.Application.Registrations.RejectRegistrations;

public sealed record RejectRegistrationsCommand(Guid ConferenceId, List<Guid> RegistrationIds) : IRequest<RegistrationBatchResponse>;
