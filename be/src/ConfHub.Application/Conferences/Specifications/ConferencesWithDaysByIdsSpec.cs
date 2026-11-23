using Ardalis.Specification;
using ConfHub.Domain.Conferences;

namespace ConfHub.Application.Conferences.Specifications;

public sealed class ConferencesWithDaysByIdsSpec : Specification<Conference>
{
    public ConferencesWithDaysByIdsSpec(List<Guid> conferenceIds)
    {
        Query.Where(conference => conferenceIds.Contains(conference.Id));
        Query.Include(conference => conference.Days);
    }
}
