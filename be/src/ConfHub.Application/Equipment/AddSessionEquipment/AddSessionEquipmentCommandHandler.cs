using ConfHub.Application.Common;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.ServiceItems;
using ConfHub.Application.Sessions;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Equipment;
using ConfHub.Domain.ServiceItems;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Equipment.AddSessionEquipment;

public sealed class AddSessionEquipmentCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<Session> sessionRepository,
    IReadRepository<ServiceItem> serviceItemRepository,
    IRepository<SessionEquipmentRequest> equipmentRequestRepository)
    : IRequestHandler<AddSessionEquipmentCommand, CreatedIdResponse>
{
    public async Task<CreatedIdResponse> Handle(AddSessionEquipmentCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var session = await sessionRepository.GetByIdAsync(request.SessionId, cancellationToken);
        session = SessionAccess.EnsureInConference(session, conference.Id, request.SessionId);
        var serviceItem = await ServiceItemAccess.LoadChosenAsync(
            serviceItemRepository, conference.Id, request.ServiceItemId, cancellationToken);
        await EquipmentAccess.EnsureNotRequestedAsync(
            equipmentRequestRepository, session.Id, serviceItem.Id, cancellationToken);

        var equipmentRequest = SessionEquipmentRequest.CreateApproved(session.Id, serviceItem, request.Quantity);
        await equipmentRequestRepository.AddAsync(equipmentRequest, cancellationToken);

        return new CreatedIdResponse(equipmentRequest.Id);
    }
}
