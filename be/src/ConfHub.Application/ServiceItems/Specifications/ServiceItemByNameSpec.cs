using Ardalis.Specification;
using ConfHub.Domain.ServiceItems;

namespace ConfHub.Application.ServiceItems.Specifications;

public sealed class ServiceItemByNameSpec : Specification<ServiceItem>
{
    public ServiceItemByNameSpec(Guid conferenceId, string nameVi)
    {
        Query.Where(serviceItem => serviceItem.ConferenceId == conferenceId && serviceItem.NameVi == nameVi);
    }
}
