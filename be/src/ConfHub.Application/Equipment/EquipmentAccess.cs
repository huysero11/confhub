using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Equipment.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Equipment;
using ConfHub.Domain.ServiceItems;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Equipment;

public static class EquipmentAccess
{
    // phiên này có phải của tôi không
    public static async Task<Session> FindMySessionAsync(
        IReadRepository<Session> sessionRepository,
        Guid sessionId,
        Guid speakerId,
        CancellationToken cancellationToken)
    {
        var session = await sessionRepository.FirstOrDefaultAsync(
            new SessionWithSpeakersByIdSpec(sessionId), cancellationToken);
        var sessionSpeaker = session?.FindSessionSpeaker(speakerId);
        if (session is null || sessionSpeaker is null || sessionSpeaker.InvitationStatus != InvitationStatus.Accepted)
        {
            throw new NotFoundException(nameof(Session), sessionId);
        }

        return session;
    }

    // yêu cầu này có thuộc phiên đó không
    public static SessionEquipmentRequest EnsureInSession(
        SessionEquipmentRequest? equipmentRequest,
        Guid sessionId,
        Guid equipmentRequestId)
    {
        if (equipmentRequest is null || equipmentRequest.SessionId != sessionId)
        {
            throw new NotFoundException(nameof(SessionEquipmentRequest), equipmentRequestId);
        }

        return equipmentRequest;
    }

    // phiên đã xin món này chưa
    public static async Task EnsureNotRequestedAsync(
        IRepository<SessionEquipmentRequest> equipmentRequestRepository,
        Guid sessionId,
        Guid serviceItemId,
        CancellationToken cancellationToken)
    {
        var isRequested = await equipmentRequestRepository.AnyAsync(
            new EquipmentRequestBySessionAndItemSpec(sessionId, serviceItemId), cancellationToken);
        if (isRequested)
        {
            throw new ConflictException(ServiceErrorCodes.EquipmentAlreadyRequested, "The session already has a request for this item.");
        }
    }
}
