using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules;

// Consumer email chỉ nhận Id → đọc lại dữ liệu mới nhất ở đây (dùng chung cho tìm người nhận và gửi từng email).
public sealed class ScheduleEmailContextLoader(
    IReadRepository<ScheduleVersion> versionRepository,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Registration> registrationRepository,
    SchedulingInputLoader inputLoader)
{
    // Null khi bản không còn là bản Published: đã có bản mới hơn được công bố, email của bản mới sẽ tới.
    public async Task<ScheduleEmailContext?> LoadAsync(Guid versionId, Guid? previousVersionId, CancellationToken cancellationToken)
    {
        var version = await versionRepository.FirstOrDefaultAsync(new ScheduleVersionWithItemsByIdSpec(versionId), cancellationToken);
        if (version is null || version.Status != ScheduleVersionStatus.Published)
        {
            return null;
        }

        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(version.ConferenceId), cancellationToken);
        if (conference is null)
        {
            return null;
        }

        ScheduleVersion? previousVersion = null;
        if (previousVersionId.HasValue)
        {
            previousVersion = await versionRepository.FirstOrDefaultAsync(
                new ScheduleVersionWithItemsByIdSpec(previousVersionId.Value), cancellationToken);
        }

        var input = await inputLoader.LoadAsync(conference, cancellationToken);
        var approvedAttendees = await registrationRepository.ListAsync(new ApprovedAttendeesSpec(conference.Id), cancellationToken);
        var audience = PublishAudienceCalculator.Calculate(version.Items, previousVersion?.Items, input, approvedAttendees);

        return new ScheduleEmailContext(version, previousVersion, conference, input, approvedAttendees, audience);
    }
}
