using ConfHub.Application.Common.Email;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Sessions.SendSpeakerInvitationEmail;

public sealed class SendSpeakerInvitationEmailCommandHandler(
    IReadRepository<Session> sessionRepository,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<User> userRepository,
    IEmailSender emailSender) : IRequestHandler<SendSpeakerInvitationEmailCommand>
{
    public async Task Handle(SendSpeakerInvitationEmailCommand request, CancellationToken cancellationToken)
    {
        // BR33: đọc lại dữ liệu mới nhất; lời mời đã bị gỡ hoặc đã được phản hồi thì không gửi.
        var session = await sessionRepository.FirstOrDefaultAsync(
            new SessionWithSpeakersByIdSpec(request.SessionId), cancellationToken);
        var invitation = session?.FindSessionSpeaker(request.SpeakerId);
        if (session is null || invitation is null || invitation.InvitationStatus != InvitationStatus.Pending)
        {
            return;
        }

        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(session.ConferenceId), cancellationToken);
        var speaker = await userRepository.GetByIdAsync(request.SpeakerId, cancellationToken);
        if (conference is null || speaker is null)
        {
            return;
        }

        var organizer = await userRepository.GetByIdAsync(conference.OwnerId, cancellationToken);
        var invitationEmail = new SpeakerInvitationEmail(
            speaker.Email,
            speaker.FullName,
            conference.NameVi,
            conference.NameEn,
            session.TitleVi,
            session.TitleEn,
            session.DurationMinutes,
            conference.Days.Min(day => day.Date),
            conference.Days.Max(day => day.Date),
            organizer?.FullName ?? string.Empty);

        await emailSender.SendSpeakerInvitationEmailAsync(invitationEmail, cancellationToken);
    }
}
