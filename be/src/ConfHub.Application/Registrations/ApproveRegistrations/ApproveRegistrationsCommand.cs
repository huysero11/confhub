using MediatR;

namespace ConfHub.Application.Registrations.ApproveRegistrations;

public sealed record ApproveRegistrationsCommand(Guid ConferenceId, List<Guid> RegistrationIds) : IRequest<RegistrationBatchResponse>;
