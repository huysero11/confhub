using MediatR;

namespace ConfHub.Application.Conferences.CloseRegistration;

public sealed record CloseRegistrationCommand(Guid ConferenceId) : IRequest<RegistrationStateResponse>;
