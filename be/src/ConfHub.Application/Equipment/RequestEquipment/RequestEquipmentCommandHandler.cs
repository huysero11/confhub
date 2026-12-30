using ConfHub.Application.Common;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.ServiceItems;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Equipment;
using ConfHub.Domain.ServiceItems;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Equipment.RequestEquipment;

public sealed class RequestEquipmentCommandHandler(
    ICurrentUser currentUser,
    IReadRepository<Session> sessionRepository,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<ServiceItem> serviceItemRepository,
    IRepository<SessionEquipmentRequest> equipmentRequestRepository)
    : IRequestHandler<RequestEquipmentCommand, CreatedIdResponse>
{
    public async Task<CreatedIdResponse> Handle(RequestEquipmentCommand request, CancellationToken cancellationToken)
    {
        var speakerId = currentUser.UserId;
        var session = await EquipmentAccess.FindMySessionAsync(sessionRepository, request.SessionId, speakerId, cancellationToken);
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(session.ConferenceId), cancellationToken)
            ?? throw new InvalidOperationException("The session must belong to a conference.");
        conference.EnsureNotFinished();

        var serviceItem = await ServiceItemAccess.LoadChosenAsync(
            serviceItemRepository, conference.Id, request.ServiceItemId, cancellationToken);
        await EquipmentAccess.EnsureNotRequestedAsync(
            equipmentRequestRepository, session.Id, serviceItem.Id, cancellationToken);

        var equipmentRequest = SessionEquipmentRequest.CreatePending(session.Id, serviceItem, request.Quantity);
        await equipmentRequestRepository.AddAsync(equipmentRequest, cancellationToken);

        return new CreatedIdResponse(equipmentRequest.Id);
    }
}
