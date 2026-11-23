using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Speakers.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Speakers;

public static class SpeakerProfileLoader
{
    public static async Task<Dictionary<Guid, SpeakerProfile>> LoadForSessionsAsync(
        IReadRepository<User> userRepository,
        IEnumerable<Session> sessions,
        CancellationToken cancellationToken)
    {
        var speakerIds = new List<Guid>();
        foreach (var session in sessions)
        {
            foreach (var sessionSpeaker in session.SessionSpeakers)
            {
                if (!speakerIds.Contains(sessionSpeaker.SpeakerId))
                {
                    speakerIds.Add(sessionSpeaker.SpeakerId);
                }
            }
        }

        var profiles = new Dictionary<Guid, SpeakerProfile>();
        if (speakerIds.Count == 0)
        {
            return profiles;
        }

        foreach (var speakerProfile in await userRepository.ListAsync(new SpeakerProfilesByIdsSpec(speakerIds), cancellationToken))
        {
            profiles[speakerProfile.Id] = speakerProfile;
        }

        return profiles;
    }
}
