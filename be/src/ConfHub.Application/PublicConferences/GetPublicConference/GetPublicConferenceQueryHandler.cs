using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Application.ServiceItems;
using ConfHub.Application.TicketTypes.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.ServiceItems;
using MediatR;

namespace ConfHub.Application.PublicConferences.GetPublicConference;

public sealed class GetPublicConferenceQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<TicketType> ticketTypeRepository,
    IReadRepository<Registration> registrationRepository,
    IReadRepository<ServiceItem> serviceItemRepository,
    ICurrentUser currentUser,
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

        // ---------- LOẠI VÉ: CÒN LẠI, ĐANG CHỜ (BR49) ----------
        var ticketTypes = await ticketTypeRepository.ListAsync(
            new TicketTypesByConferenceSpec(conference.Id), cancellationToken);
        var counts = await RegistrationCounts.LoadByTicketTypeAsync(registrationRepository, conference.Id, cancellationToken);
        var publicTicketTypes = new List<PublicTicketTypeResponse>();
        foreach (var ticketType in ticketTypes.OrderBy(ticketType => ticketType.Price))
        {
            var remaining = Math.Max(0, ticketType.Quota - ticketType.HeldCount);
            var waitlistCount = counts.TryGetValue(ticketType.Id, out var count) ? count.WaitlistCount : 0;
            publicTicketTypes.Add(new PublicTicketTypeResponse(
                ticketType.Id, ticketType.NameVi, ticketType.NameEn, ticketType.Price, remaining, waitlistCount));
        }

        var meals = await MealLoader.LoadAsync(serviceItemRepository, conference, cancellationToken);

        // ---------- ĐĂNG KÝ CỦA NGƯỜI XEM (có token) ----------
        PublicMyRegistrationResponse? myRegistration = null;
        if (currentUser.TryGetUserId(out var userId))
        {
            var registration = await registrationRepository.FirstOrDefaultAsync(
                new RegistrationByUserSpec(conference.Id, userId), cancellationToken);
            if (registration is not null)
            {
                var positions = await WaitlistPositions.LoadAsync(registrationRepository, [registration.TicketTypeId], cancellationToken);
                int? waitlistPosition = positions.TryGetValue(registration.Id, out var position) ? position : null;
                myRegistration = new PublicMyRegistrationResponse(registration.Status.ToString(), waitlistPosition);
            }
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
            publicTicketTypes,
            meals,
            myRegistration);
    }
}
