using ConfHub.Application.Common.Email;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.Registrations.SendRegistrationApprovedEmail;

public sealed class SendRegistrationApprovedEmailCommandHandler(
    IReadRepository<Registration> registrationRepository,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<TicketType> ticketTypeRepository,
    IReadRepository<User> userRepository,
    IEmailSender emailSender) : IRequestHandler<SendRegistrationApprovedEmailCommand>
{
    public async Task Handle(SendRegistrationApprovedEmailCommand request, CancellationToken cancellationToken)
    {
        // Đọc lại dữ liệu mới nhất; không còn Approved (vd đã hủy) thì không gửi.
        var registration = await registrationRepository.GetByIdAsync(request.RegistrationId, cancellationToken);
        if (registration is null || registration.Status != RegistrationStatus.Approved)
        {
            return;
        }

        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(registration.ConferenceId), cancellationToken);
        var ticketType = await ticketTypeRepository.GetByIdAsync(registration.TicketTypeId, cancellationToken);
        var attendee = await userRepository.GetByIdAsync(registration.UserId, cancellationToken);
        if (conference is null || ticketType is null || attendee is null)
        {
            return;
        }

        var approvedEmail = new RegistrationApprovedEmail(
            attendee.Email,
            attendee.FullName,
            conference.Id,
            conference.NameVi,
            conference.NameEn,
            conference.Venue,
            conference.Days.Min(day => day.Date),
            conference.Days.Max(day => day.Date),
            ticketType.NameVi,
            ticketType.NameEn);

        await emailSender.SendRegistrationApprovedEmailAsync(approvedEmail, cancellationToken);
    }
}
