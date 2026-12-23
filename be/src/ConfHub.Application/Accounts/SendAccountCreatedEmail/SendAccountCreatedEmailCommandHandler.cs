using ConfHub.Application.Common.Email;
using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Accounts;
using MediatR;

namespace ConfHub.Application.Accounts.SendAccountCreatedEmail;

public sealed class SendAccountCreatedEmailCommandHandler(
    IReadRepository<User> userRepository,
    EmailTokenIssuer emailTokenIssuer,
    IEmailSender emailSender) : IRequestHandler<SendAccountCreatedEmailCommand>
{
    public async Task Handle(SendAccountCreatedEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null || !user.CanResetPassword)
        {
            return;
        }

        // Dùng lại token đặt lại mật khẩu (trang /reset-password), chỉ khác thời hạn: người nhận không chủ động
        // yêu cầu nên có thể đọc email muộn.
        var rawToken = await emailTokenIssuer.IssueAsync(
            user.Id,
            TokenPurpose.ResetPassword,
            TokenLifetimes.SetFirstPassword,
            cancellationToken);
        if (rawToken is null)
        {
            return;
        }

        await emailSender.SendAccountCreatedEmailAsync(user.Email, user.FullName, rawToken, cancellationToken);
    }
}
