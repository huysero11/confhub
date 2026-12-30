using MediatR;

namespace ConfHub.Application.ServiceItems.GetServiceItems;

public sealed record GetServiceItemsQuery(Guid ConferenceId) : IRequest<List<ServiceItemResponse>>;
