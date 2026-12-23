using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Accounts;
using MediatR;

namespace ConfHub.Application.Accounts.RejectAccount;

public sealed class RejectAccountCommandHandler(IRepository<User> userRepository) : IRequestHandler<RejectAccountCommand>
{
    public async Task Handle(RejectAccountCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        user.Reject(request.Reason);
        await userRepository.SaveChangesAsync(cancellationToken);
    }
}
