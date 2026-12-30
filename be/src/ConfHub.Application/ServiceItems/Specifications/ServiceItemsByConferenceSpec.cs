using Ardalis.Specification;
using ConfHub.Domain.ServiceItems;

namespace ConfHub.Application.ServiceItems.Specifications;

public sealed class ServiceItemsByConferenceSpec : Specification<ServiceItem>
{
    public ServiceItemsByConferenceSpec(Guid conferenceId)
    {
        Query.Where(serviceItem => serviceItem.ConferenceId == conferenceId);
        Query.Include(serviceItem => serviceItem.Supplier);
        Query.OrderBy(serviceItem => serviceItem.CreatedAt).ThenBy(serviceItem => serviceItem.Id);
    }
}
