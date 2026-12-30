using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.ServiceItems;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.ServiceItems;
using MediatR;

namespace ConfHub.Application.Registrations.GetMyRegistration;

public sealed class GetMyRegistrationQueryHandler(
    ICurrentUser currentUser,
    IRepository<Registration> registrationRepository,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<TicketType> ticketTypeRepository,
    IReadRepository<ServiceItem> serviceItemRepository,
    VenueClock venueClock) : IRequestHandler<GetMyRegistrationQuery, MyRegistrationResponse>
{
    public async Task<MyRegistrationResponse> Handle(GetMyRegistrationQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var registration = await RegistrationAccess.FindMineAsync(registrationRepository, request.ConferenceId, userId, cancellationToken);
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken)
            ?? throw new NotFoundException(nameof(Conference), request.ConferenceId);
        var ticketType = await ticketTypeRepository.GetByIdAsync(registration.TicketTypeId, cancellationToken)
            ?? throw new InvalidOperationException("The ticket type must exist for the registration.");

        var positions = await WaitlistPositions.LoadAsync(registrationRepository, [ticketType.Id], cancellationToken);
        int? waitlistPosition = positions.TryGetValue(registration.Id, out var position) ? position : null;

        var interestSessionIds = new List<Guid>();
        foreach (var sessionInterest in registration.SessionInterests)
        {
            interestSessionIds.Add(sessionInterest.SessionId);
        }

        var meals = await MealLoader.LoadAsync(serviceItemRepository, conference, cancellationToken);
        var selectableBreakIds = conference.GetSelectableBreakIds();
        var selectedBreakIds = new List<Guid>();
        foreach (var voucher in registration.Vouchers)
        {
            if (selectableBreakIds.Contains(voucher.BreakSlotId))
            {
                selectedBreakIds.Add(voucher.BreakSlotId);
            }
        }

        var nowUtc = venueClock.UtcNow;
        var isActive = registration.Status != RegistrationStatus.Rejected
            && registration.Status != RegistrationStatus.Cancelled;

        // Chế độ ăn, suất tự chọn chỉ sửa khi đang nhận đăng ký (BR54); phiên quan tâm sửa lại được sau khi công bố (BR76).
        var canEdit = isActive && conference.IsAcceptingRegistrations(nowUtc);
        var canEditInterests = isActive && RegistrationAccess.CanEditInterests(conference, nowUtc);

        return new MyRegistrationResponse(
            conference.Id,
            conference.NameVi,
            conference.NameEn,
            conference.Venue,
            conference.Days.Min(day => day.Date),
            conference.Days.Max(day => day.Date),
            conference.GetStatus(nowUtc).ToString(),
            registration.Status.ToString(),
            new MyTicketTypeResponse(ticketType.NameVi, ticketType.NameEn, ticketType.Price),
            waitlistPosition,
            registration.DietType.ToString(),
            RegistrationInputs.ToAllergyNames(registration.Allergies),
            interestSessionIds,
            meals,
            selectedBreakIds,
            canEdit,
            canEditInterests,
            registration.CreatedAt);
    }
}
