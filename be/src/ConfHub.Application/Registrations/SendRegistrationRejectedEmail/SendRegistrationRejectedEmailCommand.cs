using MediatR;

namespace ConfHub.Application.Registrations.SendRegistrationRejectedEmail;

public sealed record SendRegistrationRejectedEmailCommand(Guid RegistrationId) : IRequest;
