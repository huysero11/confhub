using MediatR;

namespace ConfHub.Application.ServiceItems.GetSuppliers;

public sealed record GetSuppliersQuery(Guid ConferenceId) : IRequest<List<SupplierResponse>>;
