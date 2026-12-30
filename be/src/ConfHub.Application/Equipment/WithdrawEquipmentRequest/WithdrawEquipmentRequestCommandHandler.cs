using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Equipment;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Equipment.WithdrawEquipmentRequest;

public sealed class WithdrawEquipmentRequestCommandHandler(
    ICurrentUser currentUser,
    IReadRepository<Session> sessionRepository,
    IReadRepository<Conference> conferenceRepository,
    IRepository<SessionEquipmentRequest> equipmentRequestRepository) : IRequestHandler<WithdrawEquipmentRequestCommand>
{
    public async Task Handle(WithdrawEquipmentRequestCommand request, CancellationToken cancellationToken)
    {
        var speakerId = currentUser.UserId;
        var session = await EquipmentAccess.FindMySessionAsync(sessionRepository, request.SessionId, speakerId, cancellationToken);
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(session.ConferenceId), cancellationToken)
            ?? throw new InvalidOperationException("The session must belong to a conference.");
        conference.EnsureNotFinished();

        var equipmentRequest = await equipmentRequestRepository.GetByIdAsync(request.EquipmentRequestId, cancellationToken);
        equipmentRequest = EquipmentAccess.EnsureInSession(equipmentRequest, session.Id, request.EquipmentRequestId);
        equipmentRequest.EnsurePending();
        await equipmentRequestRepository.DeleteAsync(equipmentRequest, cancellationToken);
    }
}
