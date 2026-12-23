using ConfHub.Application.Accounts.Specifications;
using ConfHub.Application.Common;
using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Domain.Accounts;
using MediatR;

namespace ConfHub.Application.Accounts.CreateAccount;

public sealed class CreateAccountCommandHandler(
    IRepository<User> userRepository,
    IReadRepository<Role> roleRepository,
    IPasswordHasher passwordHasher) : IRequestHandler<CreateAccountCommand, CreatedIdResponse>
{
    public async Task<CreatedIdResponse> Handle(CreateAccountCommand request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        var existingUser = await userRepository.FirstOrDefaultAsync(new UserByEmailSpec(email), cancellationToken);
        if (existingUser is not null)
        {
            throw new ConflictException(AccountErrorCodes.EmailTaken, "Email is already in use.");
        }

        var role = await roleRepository.FirstOrDefaultAsync(new RoleByCodeSpec(request.Role), cancellationToken)
            ?? throw new NotFoundException(nameof(Role), request.Role);

        // Mật khẩu ngẫu nhiên không ai biết, kể cả quản trị viên; người nhận tự đặt qua link trong email (BR88).
        var passwordHash = passwordHasher.Hash(RandomToken.Generate());
        var user = User.CreateByAdministrator(email, passwordHash, request.FullName, role);
        await userRepository.AddAsync(user, cancellationToken);

        return new CreatedIdResponse(user.Id);
    }
}
