using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Accounts;
using MediatR;

namespace ConfHub.Application.Accounts.UnlockAccount;

public sealed class UnlockAccountCommandHandler(IRepository<User> userRepository) : IRequestHandler<UnlockAccountCommand>
{
    public async Task Handle(UnlockAccountCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        user.Unlock();
        await userRepository.SaveChangesAsync(cancellationToken);
    }
}
