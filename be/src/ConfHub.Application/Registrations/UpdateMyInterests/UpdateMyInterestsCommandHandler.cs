using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.PublicConferences;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Registrations.UpdateMyInterests;

public sealed class UpdateMyInterestsCommandHandler(
    ICurrentUser currentUser,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Session> sessionRepository,
    IRepository<Registration> registrationRepository,
    VenueClock venueClock) : IRequestHandler<UpdateMyInterestsCommand>
{
    public async Task Handle(UpdateMyInterestsCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var registration = await RegistrationAccess.FindMineAsync(registrationRepository, request.ConferenceId, userId, cancellationToken);
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = PublicConferenceAccess.EnsurePublic(conference, request.ConferenceId);
        conference.EnsureNotFinished();

        // BR55, BR76: khóa từ lúc đóng đăng ký tới lúc công bố — đây là đầu vào ma trận W của thuật toán xếp lịch.
        RegistrationAccess.EnsureCanEditInterests(conference, venueClock.UtcNow);
        await RegistrationAccess.EnsureSessionsInConferenceAsync(sessionRepository, conference.Id, request.SessionIds, cancellationToken);

        registration.ReplaceInterests(request.SessionIds);

        await registrationRepository.SaveChangesAsync(cancellationToken);
    }
}
