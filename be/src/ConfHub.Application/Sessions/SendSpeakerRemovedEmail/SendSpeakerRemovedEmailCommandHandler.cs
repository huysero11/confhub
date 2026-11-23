using ConfHub.Application.Common.Email;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Sessions.SendSpeakerRemovedEmail;

public sealed class SendSpeakerRemovedEmailCommandHandler(
    IReadRepository<Session> sessionRepository,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<User> userRepository,
    IEmailSender emailSender) : IRequestHandler<SendSpeakerRemovedEmailCommand>
{
    public async Task Handle(SendSpeakerRemovedEmailCommand request, CancellationToken cancellationToken)
    {
        // Đọc lại dữ liệu mới nhất: người đó đã được mời lại thì không báo gỡ nữa.
        // Phiên đã bị xóa sau khi gỡ thì không còn tiêu đề để báo → bỏ qua.
        var session = await sessionRepository.FirstOrDefaultAsync(
            new SessionWithSpeakersByIdSpec(request.SessionId), cancellationToken);
        if (session is null || session.FindSessionSpeaker(request.SpeakerId) is not null)
        {
            return;
        }

        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(session.ConferenceId), cancellationToken);
        var speaker = await userRepository.GetByIdAsync(request.SpeakerId, cancellationToken);
        if (conference is null || speaker is null)
        {
            return;
        }

        var organizer = await userRepository.GetByIdAsync(conference.OwnerId, cancellationToken);
        var removalEmail = new SpeakerRemovedEmail(
            speaker.Email,
            speaker.FullName,
            conference.NameVi,
            conference.NameEn,
            session.TitleVi,
            session.TitleEn,
            organizer?.FullName ?? string.Empty);

        await emailSender.SendSpeakerRemovedEmailAsync(removalEmail, cancellationToken);
    }
}
