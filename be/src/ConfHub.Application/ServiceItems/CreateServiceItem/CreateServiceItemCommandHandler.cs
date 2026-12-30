using ConfHub.Application.Common;
using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.ServiceItems.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.ServiceItems;
using MediatR;

namespace ConfHub.Application.ServiceItems.CreateServiceItem;

public sealed class CreateServiceItemCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<ServiceItem> serviceItemRepository,
    IReadRepository<User> userRepository) : IRequestHandler<CreateServiceItemCommand, CreatedIdResponse>
{
    public async Task<CreatedIdResponse> Handle(CreateServiceItemCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        await ServiceItemAccess.EnsureSupplierAsync(userRepository, request.SupplierId, cancellationToken);

        var existingServiceItem = await serviceItemRepository.FirstOrDefaultAsync(
            new ServiceItemByNameSpec(conference.Id, request.NameVi.Trim()), cancellationToken);
        if (existingServiceItem is not null)
        {
            throw new ConflictException(ServiceErrorCodes.ServiceItemNameTaken, "The name is already in use.");
        }

        var serviceItemCount = await serviceItemRepository.CountAsync(
            new ServiceItemsByConferenceSpec(conference.Id), cancellationToken);
        if (serviceItemCount >= ServiceItem.MaxPerConference)
        {
            throw new DomainException(ServiceErrorCodes.TooManyServiceItems, "A conference can have at most 30 items.");
        }

        var details = new ServiceItemDetails(
            request.NameVi,
            request.NameEn,
            request.UnitPrice,
            request.QuantityPerRoom,
            request.AvailableQuantity,
            request.SupplierId);
        var serviceItem = ServiceItem.Create(conference.Id, Enum.Parse<ServiceItemKind>(request.Kind), details);
        await serviceItemRepository.AddAsync(serviceItem, cancellationToken);

        return new CreatedIdResponse(serviceItem.Id);
    }
}
