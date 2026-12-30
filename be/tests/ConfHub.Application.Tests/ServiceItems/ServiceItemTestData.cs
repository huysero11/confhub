using ConfHub.Domain.ServiceItems;

namespace ConfHub.Application.Tests.ServiceItems;

internal static class ServiceItemTestData
{
    public static ServiceItem Create(ServiceItemKind kind, int? quantityPerRoom = null, int? availableQuantity = null)
    {
        var details = new ServiceItemDetails(" Micro ", " Microphone ", 100_000m, quantityPerRoom, availableQuantity, Guid.NewGuid());
        return ServiceItem.Create(Guid.NewGuid(), kind, details);
    }
}
