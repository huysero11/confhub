using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Application.TicketTypes.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.Registrations.GetMyRegistrations;

public sealed class GetMyRegistrationsQueryHandler(
    ICurrentUser currentUser,
    IReadRepository<Registration> registrationRepository,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<TicketType> ticketTypeRepository,
    VenueClock venueClock) : IRequestHandler<GetMyRegistrationsQuery, List<MyRegistrationListItemResponse>>
{
    public async Task<List<MyRegistrationListItemResponse>> Handle(GetMyRegistrationsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var registrations = await registrationRepository.ListAsync(new RegistrationsByUserSpec(userId), cancellationToken);
        if (registrations.Count == 0)
        {
            return [];
        }

        // Đọc theo lô: hội nghị, loại vé, vị trí chờ của mọi đăng ký — không truy vấn trong vòng lặp.
        var conferenceIds = new List<Guid>();
        var ticketTypeIds = new List<Guid>();
        foreach (var registration in registrations)
        {
            conferenceIds.Add(registration.ConferenceId);
            ticketTypeIds.Add(registration.TicketTypeId);
        }

        var conferences = await conferenceRepository.ListAsync(new ConferencesWithDaysByIdsSpec(conferenceIds), cancellationToken);
        var ticketTypes = await ticketTypeRepository.ListAsync(new TicketTypesByIdsSpec(ticketTypeIds), cancellationToken);
        var positions = await WaitlistPositions.LoadAsync(registrationRepository, ticketTypeIds, cancellationToken);
        var nowUtc = venueClock.UtcNow;

        var response = new List<MyRegistrationListItemResponse>();
        foreach (var conference in conferences.OrderBy(conference => conference.Days.Min(day => day.Date)))
        {
            var registration = registrations.Find(candidate => candidate.ConferenceId == conference.Id)
                ?? throw new InvalidOperationException("The registration must exist for the conference.");
            var ticketType = ticketTypes.Find(candidate => candidate.Id == registration.TicketTypeId)
                ?? throw new InvalidOperationException("The ticket type must exist for the registration.");
            int? waitlistPosition = positions.TryGetValue(registration.Id, out var position) ? position : null;

            response.Add(new MyRegistrationListItemResponse(
                conference.Id,
                conference.NameVi,
                conference.NameEn,
                conference.Venue,
                conference.Days.Min(day => day.Date),
                conference.Days.Max(day => day.Date),
                conference.GetStatus(nowUtc).ToString(),
                registration.Status.ToString(),
                new MyTicketTypeResponse(ticketType.NameVi, ticketType.NameEn, ticketType.Price),
                waitlistPosition));
        }

        return response;
    }
}
