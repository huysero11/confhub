using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Application.TicketTypes.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Conferences.OpenRegistration;

public sealed class OpenRegistrationCommandHandler(
    IRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<TicketType> ticketTypeRepository,
    IReadRepository<Session> sessionRepository,
    VenueClock venueClock) : IRequestHandler<OpenRegistrationCommand, RegistrationStateResponse>
{
    public async Task<RegistrationStateResponse> Handle(OpenRegistrationCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var ticketTypeCount = await ticketTypeRepository.CountAsync(
            new TicketTypesByConferenceSpec(conference.Id), cancellationToken);
        var sessionCount = await sessionRepository.CountAsync(
            new SessionsByConferenceSpec(conference.Id), cancellationToken);

        var nowUtc = venueClock.UtcNow;
        conference.OpenRegistration(
            request.RegistrationCloseAt.UtcDateTime,
            ticketTypeCount,
            sessionCount,
            nowUtc,
            venueClock.TimeZone);

        await conferenceRepository.SaveChangesAsync(cancellationToken);

        return new RegistrationStateResponse(conference.GetStatus(nowUtc).ToString(), conference.RegistrationCloseAt);
    }
}
