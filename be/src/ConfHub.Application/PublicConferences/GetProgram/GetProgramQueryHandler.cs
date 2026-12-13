using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.PublicConferences.GetProgram;

public sealed class GetProgramQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Registration> registrationRepository,
    PublicProgramLoader programLoader,
    ICurrentUser currentUser,
    VenueClock venueClock) : IRequestHandler<GetProgramQuery, ProgramResponse>
{
    public async Task<ProgramResponse> Handle(GetProgramQuery request, CancellationToken cancellationToken)
    {
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = PublicConferenceAccess.EnsurePublic(conference, request.ConferenceId);

        var program = await programLoader.LoadAsync(conference, cancellationToken);

        // ---------- PHIÊN QUAN TÂM CỦA NGƯỜI XEM (có token, UC13) — không cache ----------
        List<Guid>? myInterestSessionIds = null;
        var canEditInterests = false;
        if (currentUser.TryGetUserId(out var userId))
        {
            var registration = await registrationRepository.FirstOrDefaultAsync(
                new RegistrationByUserSpec(conference.Id, userId), cancellationToken);
            if (registration is not null
                && registration.Status != RegistrationStatus.Rejected
                && registration.Status != RegistrationStatus.Cancelled)
            {
                myInterestSessionIds = [];
                foreach (var sessionInterest in registration.SessionInterests)
                {
                    myInterestSessionIds.Add(sessionInterest.SessionId);
                }

                canEditInterests = RegistrationAccess.CanEditInterests(conference, venueClock.UtcNow);
            }
        }

        return new ProgramResponse(
            program.IsScheduled,
            program.Tracks,
            program.Days,
            program.Sessions,
            myInterestSessionIds,
            canEditInterests);
    }
}
