using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.ServiceItems.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using MediatR;

namespace ConfHub.Application.ServiceItems.GetSuppliers;

public sealed class GetSuppliersQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<User> userRepository) : IRequestHandler<GetSuppliersQuery, List<SupplierResponse>>
{
    public async Task<List<SupplierResponse>> Handle(GetSuppliersQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        return await userRepository.ListAsync(new SupplierResponsesSpec(), cancellationToken);
    }
}
