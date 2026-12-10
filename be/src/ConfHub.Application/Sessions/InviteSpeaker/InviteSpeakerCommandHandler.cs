using ConfHub.Application.Accounts.Specifications;
using ConfHub.Application.Common;
using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Sessions.InviteSpeaker;

public sealed class InviteSpeakerCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<Session> sessionRepository,
    IReadRepository<User> userRepository) : IRequestHandler<InviteSpeakerCommand, CreatedIdResponse>
{
    public async Task<CreatedIdResponse> Handle(InviteSpeakerCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var session = await sessionRepository.FirstOrDefaultAsync(
            new SessionWithSpeakersByIdSpec(request.SessionId), cancellationToken);
        session = SessionAccess.EnsureInConference(session, conference.Id, request.SessionId);

        // BR32: chỉ mời tài khoản đã có và đang Active.
        var speaker = await userRepository.FirstOrDefaultAsync(
            new UserByEmailSpec(User.NormalizeEmail(request.Email)), cancellationToken);
        if (speaker is null || speaker.Status != UserStatus.Active)
        {
            throw new DomainException(ConferenceErrorCodes.SpeakerAccountNotFound, "No active account uses this email.");
        }

        if (session.FindSessionSpeaker(speaker.Id) is not null)
        {
            throw new ConflictException(ConferenceErrorCodes.SpeakerAlreadyInvited, "The speaker is already invited to the session.");
        }

        session.InviteSpeaker(speaker.Id);

        await sessionRepository.SaveChangesAsync(cancellationToken);
        return new CreatedIdResponse(speaker.Id);
    }
}
