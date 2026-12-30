using Ardalis.Specification;
using ConfHub.Domain.Equipment;

namespace ConfHub.Application.Equipment.Specifications;

public sealed class EquipmentRequestBySessionAndItemSpec : Specification<SessionEquipmentRequest>
{
    public EquipmentRequestBySessionAndItemSpec(Guid sessionId, Guid serviceItemId)
    {
        Query.Where(equipmentRequest => equipmentRequest.SessionId == sessionId
            && equipmentRequest.ServiceItemId == serviceItemId);
    }
}
