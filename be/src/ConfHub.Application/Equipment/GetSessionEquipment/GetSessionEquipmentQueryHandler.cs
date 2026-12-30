using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Equipment.Specifications;
using ConfHub.Application.ServiceItems.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Equipment;
using ConfHub.Domain.ServiceItems;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Equipment.GetSessionEquipment;

// màn hình thanh bên phải khi diễn giả bấm vào nút thiết bị
public sealed class GetSessionEquipmentQueryHandler(
    ICurrentUser currentUser,
    IReadRepository<Session> sessionRepository,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<ServiceItem> serviceItemRepository,
    IReadRepository<SessionEquipmentRequest> equipmentRequestRepository)
    : IRequestHandler<GetSessionEquipmentQuery, SessionEquipmentResponse>
{
    public async Task<SessionEquipmentResponse> Handle(GetSessionEquipmentQuery request, CancellationToken cancellationToken)
    {
        var speakerId = currentUser.UserId;
        var session = await EquipmentAccess.FindMySessionAsync(sessionRepository, request.SessionId, speakerId, cancellationToken);
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(session.ConferenceId), cancellationToken)
            ?? throw new InvalidOperationException("The session must belong to a conference.");

        var items = new List<RentalItemResponse>();
        var serviceItems = await serviceItemRepository.ListAsync(
            new ServiceItemsByConferenceSpec(conference.Id), cancellationToken);
        foreach (var serviceItem in serviceItems)
        {
            if (serviceItem.Kind == ServiceItemKind.Rental)
            {
                items.Add(new RentalItemResponse(
                    serviceItem.Id, serviceItem.NameVi, serviceItem.NameEn, serviceItem.QuantityPerRoom ?? 0));
            }
        }

        var requests = new List<MyEquipmentRequestResponse>();
        var equipmentRequests = await equipmentRequestRepository.ListAsync(
            new EquipmentRequestsBySessionsSpec([session.Id]), cancellationToken);
        foreach (var equipmentRequest in equipmentRequests)
        {
            requests.Add(new MyEquipmentRequestResponse(
                equipmentRequest.Id,
                equipmentRequest.ServiceItemId,
                equipmentRequest.Quantity,
                equipmentRequest.Status.ToString()));
        }

        var canEdit = conference.Status != ConferenceStatus.Finished;
        return new SessionEquipmentResponse(canEdit, items, requests);
    }
}
