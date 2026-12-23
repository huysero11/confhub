using ConfHub.Application.Common.Email;
using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Accounts;
using MediatR;

namespace ConfHub.Application.Accounts.SendAccountReviewResultEmail;

public sealed class SendAccountReviewResultEmailCommandHandler(
    IReadRepository<User> userRepository,
    IEmailSender emailSender) : IRequestHandler<SendAccountReviewResultEmailCommand>
{
    public async Task Handle(SendAccountReviewResultEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return;
        }

        // Trạng thái đã đổi tiếp trong lúc chờ (vd vừa duyệt thì bị khóa) → email này không còn đúng, bỏ qua.
        var expectedStatus = request.IsApproved ? UserStatus.Active : UserStatus.Locked;
        if (user.Status != expectedStatus)
        {
            return;
        }

        var reviewResultEmail = new AccountReviewResultEmail(user.Email, user.FullName, request.IsApproved, request.Reason);
        await emailSender.SendAccountReviewResultEmailAsync(reviewResultEmail, cancellationToken);
    }
}
