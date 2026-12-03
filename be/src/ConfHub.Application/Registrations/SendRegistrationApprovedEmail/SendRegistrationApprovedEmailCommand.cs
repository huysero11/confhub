using MediatR;

namespace ConfHub.Application.Registrations.SendRegistrationApprovedEmail;

public sealed record SendRegistrationApprovedEmailCommand(Guid RegistrationId) : IRequest;
