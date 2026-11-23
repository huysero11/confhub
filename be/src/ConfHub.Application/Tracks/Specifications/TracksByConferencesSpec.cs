using Ardalis.Specification;
using ConfHub.Domain.Conferences;

namespace ConfHub.Application.Tracks.Specifications;

public sealed class TracksByConferencesSpec : Specification<Track>
{
    public TracksByConferencesSpec(List<Guid> conferenceIds)
    {
        Query.Where(track => conferenceIds.Contains(track.ConferenceId));
        Query.OrderBy(track => track.CreatedAt).ThenBy(track => track.Id);
    }
}
