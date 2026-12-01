using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.TicketTypes.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.PublicConferences.GetPublicConference;

public sealed class GetPublicConferenceQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<TicketType> ticketTypeRepository,
    VenueClock venueClock) : IRequestHandler<GetPublicConferenceQuery, PublicConferenceDetailResponse>
{
    public async Task<PublicConferenceDetailResponse> Handle(GetPublicConferenceQuery request, CancellationToken cancellationToken)
    {
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = PublicConferenceAccess.EnsurePublic(conference, request.ConferenceId);

        var days = new List<PublicConferenceDayResponse>();
        foreach (var day in conference.Days.OrderBy(day => day.Date))
        {
            days.Add(new PublicConferenceDayResponse(day.Date, day.Hours.Start, day.Hours.End));
        }

        var ticketTypes = await ticketTypeRepository.ListAsync(
            new TicketTypesByConferenceSpec(conference.Id), cancellationToken);
        var publicTicketTypes = new List<PublicTicketTypeResponse>();
        foreach (var ticketType in ticketTypes.OrderBy(ticketType => ticketType.Price))
        {
            var remaining = Math.Max(0, ticketType.Quota - ticketType.HeldCount);
            publicTicketTypes.Add(new PublicTicketTypeResponse(
                ticketType.Id, ticketType.NameVi, ticketType.NameEn, ticketType.Price, remaining));
        }

        return new PublicConferenceDetailResponse(
            conference.Id,
            conference.NameVi,
            conference.NameEn,
            conference.DescriptionVi,
            conference.DescriptionEn,
            conference.Venue,
            conference.GetStatus(venueClock.UtcNow).ToString(),
            conference.RegistrationCloseAt,
            conference.RequireApproval,
            days,
            publicTicketTypes);
    }
}
