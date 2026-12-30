using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.ServiceItems.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.ServiceItems;
using MediatR;

namespace ConfHub.Application.ServiceItems.GetServiceItems;

public sealed class GetServiceItemsQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<ServiceItem> serviceItemRepository) : IRequestHandler<GetServiceItemsQuery, List<ServiceItemResponse>>
{
    public async Task<List<ServiceItemResponse>> Handle(GetServiceItemsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var serviceItems = await serviceItemRepository.ListAsync(
            new ServiceItemsByConferenceSpec(conference.Id), cancellationToken);
        var responses = new List<ServiceItemResponse>();
        foreach (var serviceItem in serviceItems)
        {
            responses.Add(ServiceItemResponse.FromServiceItem(serviceItem));
        }

        return responses;
    }
}
