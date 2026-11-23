using Ardalis.Specification;
using ConfHub.Domain.Accounts;

namespace ConfHub.Application.Speakers.Specifications;

public sealed class SpeakerProfilesByIdsSpec : Specification<User, SpeakerProfile>
{
    public SpeakerProfilesByIdsSpec(List<Guid> speakerIds)
    {
        Query.Where(user => speakerIds.Contains(user.Id))
            .Select(user => new SpeakerProfile(user.Id, user.FullName, user.Email, user.Organization));
    }
}
