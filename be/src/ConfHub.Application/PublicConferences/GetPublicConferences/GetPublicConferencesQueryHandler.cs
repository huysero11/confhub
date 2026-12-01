using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Time;
using ConfHub.Application.PublicConferences.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.PublicConferences.GetPublicConferences;

public sealed class GetPublicConferencesQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Session> sessionRepository,
    IReadRepository<TicketType> ticketTypeRepository,
    VenueClock venueClock) : IRequestHandler<GetPublicConferencesQuery, PublicConferencePageResponse>
{
    public async Task<PublicConferencePageResponse> Handle(GetPublicConferencesQuery request, CancellationToken cancellationToken)
    {
        var nowUtc = venueClock.UtcNow;
        var filter = request.Filter ?? PublicConferenceFilters.Upcoming;
        var spec = new PublicConferencesSpec(request.Q, filter, venueClock.Today, nowUtc, request.Page);

        // CountAsync chỉ áp điều kiện lọc, bỏ qua sắp xếp và phân trang của spec.
        var conferences = await conferenceRepository.ListAsync(spec, cancellationToken);
        var total = await conferenceRepository.CountAsync(spec, cancellationToken);

        var conferenceIds = new List<Guid>();
        foreach (var conference in conferences)
        {
            conferenceIds.Add(conference.Id);
        }

        var sessionCounts = new Dictionary<Guid, int>();
        var minPrices = new Dictionary<Guid, decimal>();
        if (conferenceIds.Count > 0)
        {
            var sessionConferenceIds = await sessionRepository.ListAsync(
                new SessionConferenceIdsSpec(conferenceIds), cancellationToken);
            foreach (var conferenceId in sessionConferenceIds)
            {
                sessionCounts.TryGetValue(conferenceId, out var count);
                sessionCounts[conferenceId] = count + 1;
            }

            var prices = await ticketTypeRepository.ListAsync(new TicketTypePricesSpec(conferenceIds), cancellationToken);
            foreach (var ticketTypePrice in prices)
            {
                if (!minPrices.TryGetValue(ticketTypePrice.ConferenceId, out var minPrice) || ticketTypePrice.Price < minPrice)
                {
                    minPrices[ticketTypePrice.ConferenceId] = ticketTypePrice.Price;
                }
            }
        }

        var items = new List<PublicConferenceListItemResponse>();
        foreach (var conference in conferences)
        {
            sessionCounts.TryGetValue(conference.Id, out var sessionCount);
            decimal? minPrice = minPrices.TryGetValue(conference.Id, out var price) ? price : null;
            var status = Conference.EffectiveStatus(
                Enum.Parse<ConferenceStatus>(conference.Status), conference.RegistrationCloseAt, nowUtc);

            items.Add(conference with
            {
                Status = status.ToString(),
                SessionCount = sessionCount,
                MinPrice = minPrice
            });
        }

        return new PublicConferencePageResponse(items, request.Page, PublicConferencesSpec.PageSize, total);
    }
}
