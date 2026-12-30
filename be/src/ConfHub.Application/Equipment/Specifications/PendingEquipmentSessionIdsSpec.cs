using Ardalis.Specification;
using ConfHub.Domain.Equipment;

namespace ConfHub.Application.Equipment.Specifications;

public sealed class PendingEquipmentSessionIdsSpec : Specification<SessionEquipmentRequest, Guid>
{
    public PendingEquipmentSessionIdsSpec(List<Guid> sessionIds)
    {
        Query.Where(equipmentRequest => sessionIds.Contains(equipmentRequest.SessionId)
            && equipmentRequest.Status == EquipmentRequestStatus.Pending);
        Query.Select(equipmentRequest => equipmentRequest.SessionId);
    }
}
