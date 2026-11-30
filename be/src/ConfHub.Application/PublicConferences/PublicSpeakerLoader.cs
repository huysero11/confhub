using ConfHub.Application.Common.Persistence;
using ConfHub.Application.PublicConferences.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.PublicConferences;

public static class PublicSpeakerLoader
{
    // BR48: chỉ diễn giả đã nhận lời được hiện công khai. Gom Id của mọi phiên rồi đọc hồ sơ một lần (tránh N+1).
    public static async Task<Dictionary<Guid, PublicSpeakerProfile>> LoadAcceptedAsync(
        IReadRepository<User> userRepository,
        IEnumerable<Session> sessions,
        CancellationToken cancellationToken)
    {
        var speakerIds = new List<Guid>();
        foreach (var session in sessions)
        {
            foreach (var sessionSpeaker in AcceptedSessionSpeakers(session))
            {
                if (!speakerIds.Contains(sessionSpeaker.SpeakerId))
                {
                    speakerIds.Add(sessionSpeaker.SpeakerId);
                }
            }
        }

        var profiles = new Dictionary<Guid, PublicSpeakerProfile>();
        if (speakerIds.Count == 0)
        {
            return profiles;
        }

        var speakerProfiles = await userRepository.ListAsync(new PublicSpeakerProfilesByIdsSpec(speakerIds), cancellationToken);
        foreach (var speakerProfile in speakerProfiles)
        {
            profiles[speakerProfile.Id] = speakerProfile;
        }

        return profiles;
    }

    // Diễn giả đã nhận lời của phiên, theo thứ tự được mời.
    public static List<SessionSpeaker> AcceptedSessionSpeakers(Session session)
    {
        var acceptedSessionSpeakers = new List<SessionSpeaker>();
        foreach (var sessionSpeaker in session.SessionSpeakers.OrderBy(sessionSpeaker => sessionSpeaker.CreatedAt))
        {
            if (sessionSpeaker.InvitationStatus == InvitationStatus.Accepted)
            {
                acceptedSessionSpeakers.Add(sessionSpeaker);
            }
        }

        return acceptedSessionSpeakers;
    }
}
