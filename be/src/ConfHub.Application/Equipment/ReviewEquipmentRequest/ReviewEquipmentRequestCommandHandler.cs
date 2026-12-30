using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Equipment;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Equipment.ReviewEquipmentRequest;

public sealed class ReviewEquipmentRequestCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<SessionEquipmentRequest> equipmentRequestRepository,
    IReadRepository<Session> sessionRepository) : IRequestHandler<ReviewEquipmentRequestCommand>
{
    public async Task Handle(ReviewEquipmentRequestCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        // Yêu cầu chỉ biết phiên của mình → hỏi phiên xem có thuộc hội nghị này không; sai thì 404 (BR16).
        var equipmentRequest = await equipmentRequestRepository.GetByIdAsync(request.EquipmentRequestId, cancellationToken)
            ?? throw new NotFoundException(nameof(SessionEquipmentRequest), request.EquipmentRequestId);
        var session = await sessionRepository.GetByIdAsync(equipmentRequest.SessionId, cancellationToken);
        if (session is null || session.ConferenceId != conference.Id)
        {
            throw new NotFoundException(nameof(SessionEquipmentRequest), request.EquipmentRequestId);
        }

        equipmentRequest.Review(request.IsApproved, request.Quantity ?? equipmentRequest.Quantity);
        await equipmentRequestRepository.SaveChangesAsync(cancellationToken);
    }
}
