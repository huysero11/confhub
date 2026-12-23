using ConfHub.Application.Accounts.Specifications;
using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Common;
using MediatR;

namespace ConfHub.Application.Accounts.LockAccount;

public sealed class LockAccountCommandHandler(
    ICurrentUser currentUser,
    IRepository<User> userRepository,
    IRepository<UserToken> userTokenRepository,
    TimeProvider timeProvider) : IRequestHandler<LockAccountCommand>
{
    public async Task Handle(LockAccountCommand request, CancellationToken cancellationToken)
    {
        // Tự khóa mình thì có thể không còn ai mở lại được (BR87).
        if (request.UserId == currentUser.UserId)
        {
            throw new DomainException(AccountErrorCodes.CannotLockSelf, "Administrators cannot lock their own account.");
        }

        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);
        user.Lock();

        // Thu hồi mọi phiên: access token đang có còn dùng được tối đa 15 phút, sau đó không làm mới được nữa.
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var refreshTokens = await userTokenRepository.ListAsync(
            new ActiveUserTokensSpec(user.Id, TokenPurpose.Refresh, now), cancellationToken);
        foreach (var refreshToken in refreshTokens)
        {
            refreshToken.MarkUsed(now);
        }

        // Các repository dùng chung một DbContext: lần lưu này ghi cả trạng thái lẫn các token vừa thu hồi.
        await userRepository.SaveChangesAsync(cancellationToken);
    }
}
