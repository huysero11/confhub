using ConfHub.Application.Common.Email;
using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.Registrations.SendRegistrationRejectedEmail;

public sealed class SendRegistrationRejectedEmailCommandHandler(
    IReadRepository<Registration> registrationRepository,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<User> userRepository,
    IEmailSender emailSender) : IRequestHandler<SendRegistrationRejectedEmailCommand>
{
    public async Task Handle(SendRegistrationRejectedEmailCommand request, CancellationToken cancellationToken)
    {
        var registration = await registrationRepository.GetByIdAsync(request.RegistrationId, cancellationToken);
        if (registration is null || registration.Status != RegistrationStatus.Rejected)
        {
            return;
        }

        var conference = await conferenceRepository.GetByIdAsync(registration.ConferenceId, cancellationToken);
        var attendee = await userRepository.GetByIdAsync(registration.UserId, cancellationToken);
        if (conference is null || attendee is null)
        {
            return;
        }

        var rejectedEmail = new RegistrationRejectedEmail(attendee.Email, attendee.FullName, conference.NameVi, conference.NameEn);

        await emailSender.SendRegistrationRejectedEmailAsync(rejectedEmail, cancellationToken);
    }
}
