using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Accounts;
using MediatR;

namespace ConfHub.Application.Accounts.ApproveAccount;

public sealed class ApproveAccountCommandHandler(IRepository<User> userRepository) : IRequestHandler<ApproveAccountCommand>
{
    public async Task Handle(ApproveAccountCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        user.Approve();
        await userRepository.SaveChangesAsync(cancellationToken);
    }
}
