using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Equipment.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Equipment;
using ConfHub.Domain.ServiceItems;
using MediatR;

namespace ConfHub.Application.ServiceItems.DeleteServiceItem;

public sealed class DeleteServiceItemCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<ServiceItem> serviceItemRepository,
    IReadRepository<SessionEquipmentRequest> equipmentRequestRepository) : IRequestHandler<DeleteServiceItemCommand>
{
    public async Task Handle(DeleteServiceItemCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var serviceItem = await serviceItemRepository.GetByIdAsync(request.ServiceItemId, cancellationToken);
        serviceItem = ServiceItemAccess.EnsureInConference(serviceItem, conference.Id, request.ServiceItemId);

        // BR91: đang phục vụ trong khung nghỉ hoặc có phiên yêu cầu thì không xóa.
        var isRequested = await equipmentRequestRepository.AnyAsync(
            new EquipmentRequestsByServiceItemSpec(serviceItem.Id), cancellationToken);
        if (isRequested || conference.UsesServiceItem(serviceItem.Id))
        {
            throw new ConflictException(ServiceErrorCodes.ServiceItemInUse, "The item is used by a break or a session.");
        }

        await serviceItemRepository.DeleteAsync(serviceItem, cancellationToken);
    }
}
