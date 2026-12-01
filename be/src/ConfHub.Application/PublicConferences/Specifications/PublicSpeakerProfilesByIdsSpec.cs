using Ardalis.Specification;
using ConfHub.Domain.Accounts;

namespace ConfHub.Application.PublicConferences.Specifications;

public sealed class PublicSpeakerProfilesByIdsSpec : Specification<User, PublicSpeakerProfile>
{
    public PublicSpeakerProfilesByIdsSpec(List<Guid> speakerIds)
    {
        Query.Where(user => speakerIds.Contains(user.Id))
            .Select(user => new PublicSpeakerProfile(user.Id, user.FullName, user.Organization, user.Bio));
    }
}
