using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.PublicConferences;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Registrations.Register;

public sealed class RegisterCommandHandler(
    ICurrentUser currentUser,
    IReadRepository<Conference> conferenceRepository,
    IRepository<TicketType> ticketTypeRepository,
    IReadRepository<Session> sessionRepository,
    IRepository<Registration> registrationRepository,
    VenueClock venueClock) : IRequestHandler<RegisterCommand, RegisterResponse>
{
    public async Task<RegisterResponse> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = PublicConferenceAccess.EnsurePublic(conference, request.ConferenceId);
        RegistrationAccess.EnsureAcceptingRegistrations(conference, venueClock.UtcNow);

        if (conference.IsOwnedBy(userId))
        {
            throw new DomainException(RegistrationErrorCodes.CannotRegisterOwnConference, "Organizers cannot register for their own conference.");
        }

        var existingRegistration = await registrationRepository.FirstOrDefaultAsync(
            new RegistrationByUserSpec(conference.Id, userId), cancellationToken);
        if (existingRegistration is not null)
        {
            throw new ConflictException(RegistrationErrorCodes.AlreadyRegistered, "You have already registered for this conference.");
        }

        var ticketType = await ticketTypeRepository.GetByIdAsync(request.TicketTypeId, cancellationToken);
        if (ticketType is null || ticketType.ConferenceId != conference.Id)
        {
            throw RegistrationAccess.CreateValidationException(
                "TicketTypeId", RegistrationErrorCodes.TicketTypeNotInConference, "The ticket type does not belong to this conference.");
        }

        await RegistrationAccess.EnsureSessionsInConferenceAsync(sessionRepository, conference.Id, request.SessionIds, cancellationToken);
        RegistrationAccess.EnsureBreaksSelectable(conference, request.OptionalBreakIds, "OptionalBreakIds");

        var seatHeld = ticketType.TryHoldSeat();
        var registration = Registration.Create(
            conference.Id,
            userId,
            ticketType.Id,
            RegistrationInputs.ToDietType(request.DietType),
            RegistrationInputs.ToAllergies(request.Allergies),
            request.SessionIds,
            seatHeld,
            conference.RequireApproval);
        registration.ReplaceOptionalMeals(conference.GetSelectableBreakIds(), request.OptionalBreakIds);

        // Một lần lưu cho cả HeldCount của loại vé và đăng ký mới kèm voucher tự chọn (cùng DbContext). Người khác vừa giữ chỗ
        // → UPDATE TicketTypes không khớp HeldCount cũ → 409 ConcurrencyConflict (BR52, EfRepository).
        await registrationRepository.AddAsync(registration, cancellationToken);

        int? waitlistPosition = null;
        if (registration.Status == RegistrationStatus.Waitlisted)
        {
            var positions = await WaitlistPositions.LoadAsync(registrationRepository, [ticketType.Id], cancellationToken);
            waitlistPosition = positions[registration.Id];
        }

        return new RegisterResponse(registration.Status.ToString(), waitlistPosition);
    }
}
