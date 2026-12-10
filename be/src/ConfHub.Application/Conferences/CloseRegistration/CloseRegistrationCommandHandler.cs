using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Domain.Conferences;
using MediatR;

namespace ConfHub.Application.Conferences.CloseRegistration;

public sealed class CloseRegistrationCommandHandler(
    IRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    VenueClock venueClock) : IRequestHandler<CloseRegistrationCommand, RegistrationStateResponse>
{
    public async Task<RegistrationStateResponse> Handle(CloseRegistrationCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var nowUtc = venueClock.UtcNow;
        conference.CloseRegistration(nowUtc);

        await conferenceRepository.SaveChangesAsync(cancellationToken);

        return new RegistrationStateResponse(conference.GetStatus(nowUtc).ToString(), conference.RegistrationCloseAt);
    }
}
