using MediatR;

namespace ConfHub.Application.Registrations.GetMyRegistration;

public sealed record GetMyRegistrationQuery(Guid ConferenceId) : IRequest<MyRegistrationResponse>;
