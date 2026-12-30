using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.ServiceItems.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.ServiceItems;
using MediatR;

namespace ConfHub.Application.ServiceItems.UpdateServiceItem;

public sealed class UpdateServiceItemCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<ServiceItem> serviceItemRepository,
    IReadRepository<User> userRepository) : IRequestHandler<UpdateServiceItemCommand>
{
    public async Task Handle(UpdateServiceItemCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var serviceItem = await serviceItemRepository.GetByIdAsync(request.ServiceItemId, cancellationToken);
        serviceItem = ServiceItemAccess.EnsureInConference(serviceItem, conference.Id, request.ServiceItemId);

        // Giữ nguyên nhà cung cấp thì không kiểm lại: tài khoản đó bị khóa sau này vẫn sửa được giá, tên.
        if (request.SupplierId != serviceItem.SupplierId)
        {
            await ServiceItemAccess.EnsureSupplierAsync(userRepository, request.SupplierId, cancellationToken);
        }

        var existingServiceItem = await serviceItemRepository.FirstOrDefaultAsync(
            new ServiceItemByNameSpec(conference.Id, request.NameVi.Trim()), cancellationToken);
        if (existingServiceItem is not null && existingServiceItem.Id != serviceItem.Id)
        {
            throw new ConflictException(ServiceErrorCodes.ServiceItemNameTaken, "The name is already in use.");
        }

        var details = new ServiceItemDetails(
            request.NameVi,
            request.NameEn,
            request.UnitPrice,
            request.QuantityPerRoom,
            request.AvailableQuantity,
            request.SupplierId);
        serviceItem.Update(details);
        await serviceItemRepository.SaveChangesAsync(cancellationToken);
    }
}
