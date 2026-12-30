using Ardalis.Specification;
using ConfHub.Domain.Equipment;

namespace ConfHub.Application.Equipment.Specifications;

public sealed class EquipmentRequestsBySessionsSpec : Specification<SessionEquipmentRequest>
{
    public EquipmentRequestsBySessionsSpec(List<Guid> sessionIds)
    {
        Query.Where(equipmentRequest => sessionIds.Contains(equipmentRequest.SessionId));
        Query.OrderBy(equipmentRequest => equipmentRequest.CreatedAt).ThenBy(equipmentRequest => equipmentRequest.Id);
    }
}
