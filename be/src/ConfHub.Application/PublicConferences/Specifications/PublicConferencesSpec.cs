using Ardalis.Specification;
using ConfHub.Domain.Conferences;

namespace ConfHub.Application.PublicConferences.Specifications;

public sealed class PublicConferencesSpec : Specification<Conference, PublicConferenceListItemResponse>
{
    public const int PageSize = 12;

    public PublicConferencesSpec(string? searchText, string filter, DateOnly today, DateTime nowUtc, int page)
    {
        Query.Where(conference => conference.Status != ConferenceStatus.Draft);

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var term = searchText.Trim();
            Query.Where(conference => conference.NameVi.Contains(term)
                || conference.NameEn.Contains(term)
                || conference.Venue.Contains(term));
        }

        if (filter == PublicConferenceFilters.Open)
        {
            // Cùng quy tắc Conference.EffectiveStatus (BR42): đang mở và chưa tới hạn.
            Query.Where(conference => conference.Status == ConferenceStatus.RegistrationOpen
                && conference.RegistrationCloseAt > nowUtc);
        }
        else if (filter == PublicConferenceFilters.Past)
        {
            Query.Where(conference => conference.Days.Max(day => day.Date) < today);
        }
        else
        {
            Query.Where(conference => conference.Days.Max(day => day.Date) >= today);
        }

        if (filter == PublicConferenceFilters.Past)
        {
            Query.OrderByDescending(conference => conference.Days.Min(day => day.Date)).ThenBy(conference => conference.Id);
        }
        else
        {
            Query.OrderBy(conference => conference.Days.Min(day => day.Date)).ThenBy(conference => conference.Id);
        }

        Query.Skip((page - 1) * PageSize).Take(PageSize);

        // Status, SessionCount, MinPrice: handler điền sau (trạng thái hiệu lực, đếm theo lô).
        Query.Select(conference => new PublicConferenceListItemResponse(
            conference.Id,
            conference.NameVi,
            conference.NameEn,
            conference.Venue,
            conference.Days.Min(day => day.Date),
            conference.Days.Max(day => day.Date),
            conference.Status.ToString(),
            conference.RegistrationCloseAt,
            0,
            null));
    }
}
