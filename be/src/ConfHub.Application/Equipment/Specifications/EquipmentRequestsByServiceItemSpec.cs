using Ardalis.Specification;
using ConfHub.Domain.Equipment;

namespace ConfHub.Application.Equipment.Specifications;

public sealed class EquipmentRequestsByServiceItemSpec : Specification<SessionEquipmentRequest>
{
    public EquipmentRequestsByServiceItemSpec(Guid serviceItemId)
    {
        Query.Where(equipmentRequest => equipmentRequest.ServiceItemId == serviceItemId);
    }
}
