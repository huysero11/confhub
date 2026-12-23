namespace ConfHub.Application.Common.Email;

// Cổng gửi email. Infrastructure cài đặt bằng MailKit; test thay bằng bản giả.
public interface IEmailSender
{
    Task SendVerificationEmailAsync(string email, string fullName, string rawToken, CancellationToken cancellationToken);
    Task SendPasswordResetEmailAsync(string email, string fullName, string rawToken, CancellationToken cancellationToken);
    Task SendAccountCreatedEmailAsync(string email, string fullName, string rawToken, CancellationToken cancellationToken);
    Task SendAccountReviewResultEmailAsync(AccountReviewResultEmail reviewResult, CancellationToken cancellationToken);
    Task SendSpeakerInvitationEmailAsync(SpeakerInvitationEmail invitation, CancellationToken cancellationToken);
    Task SendSpeakerRemovedEmailAsync(SpeakerRemovedEmail removal, CancellationToken cancellationToken);
    Task SendRegistrationApprovedEmailAsync(RegistrationApprovedEmail approval, CancellationToken cancellationToken);
    Task SendRegistrationRejectedEmailAsync(RegistrationRejectedEmail rejection, CancellationToken cancellationToken);
    Task SendScheduleEmailAsync(ScheduleEmail schedule, CancellationToken cancellationToken);
}
