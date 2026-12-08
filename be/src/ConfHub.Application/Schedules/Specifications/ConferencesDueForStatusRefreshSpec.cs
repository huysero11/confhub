using Ardalis.Specification;
using ConfHub.Domain.Conferences;

namespace ConfHub.Application.Schedules.Specifications;

// BR81: hội nghị đang mở đã qua hạn đăng ký, hoặc đã đóng / đã công bố mà mọi ngày đã qua.
public sealed class ConferencesDueForStatusRefreshSpec : Specification<Conference>
{
    public ConferencesDueForStatusRefreshSpec(DateTime nowUtc, DateOnly today)
    {
        Query.Where(conference =>
            (conference.Status == ConferenceStatus.RegistrationOpen && conference.RegistrationCloseAt <= nowUtc)
            || ((conference.Status == ConferenceStatus.RegistrationClosed || conference.Status == ConferenceStatus.Scheduled)
                && conference.Days.All(day => day.Date < today)));
        Query.Include(conference => conference.Days);
    }
}
