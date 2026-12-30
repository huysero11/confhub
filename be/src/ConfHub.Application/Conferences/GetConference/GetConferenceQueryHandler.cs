using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Application.Speakers;
using ConfHub.Application.Speakers.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Speakers;
using MediatR;

namespace ConfHub.Application.Conferences.GetConference;

public sealed class GetConferenceQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<SpeakerAvailability> availabilityRepository,
    IReadRepository<ScheduleVersion> versionRepository,
    IReadRepository<Registration> registrationRepository,
    VenueClock venueClock) : IRequestHandler<GetConferenceQuery, ConferenceDetailResponse>
{
    public async Task<ConferenceDetailResponse> Handle(GetConferenceQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);

        // biến conference ở trên lấy từ id trong url, nên có thể là của người khác nếu gõ id của người khác trên url
        // nên phải kiểm tra ownerId của conference đấy có giống userId từ currentUser không
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var availabilityCounts = new Dictionary<Guid, int>();
        var availabilityDayIds = await availabilityRepository.ListAsync(
            new AvailabilityDayIdsSpec(SpeakerAvailabilityService.GetDayIds(conference)), cancellationToken);
        foreach (var dayId in availabilityDayIds)
        {
            availabilityCounts.TryGetValue(dayId, out var count);
            availabilityCounts[dayId] = count + 1;
        }

        var publishedSessionCounts = new Dictionary<Guid, int>();
        var publishedVersion = await versionRepository.FirstOrDefaultAsync(
            new PublishedScheduleVersionByConferenceSpec(conference.Id), cancellationToken);
        if (publishedVersion is not null)
        {
            foreach (var item in publishedVersion.Items)
            {
                if (item.ConferenceDayId.HasValue)
                {
                    publishedSessionCounts.TryGetValue(item.ConferenceDayId.Value, out var count);
                    publishedSessionCounts[item.ConferenceDayId.Value] = count + 1;
                }
            }
        }

        var voucherCounts = new Dictionary<Guid, int>();
        var voucherBreakIds = await registrationRepository.ListAsync(new VoucherBreakIdsSpec(conference.Id), cancellationToken);
        foreach (var breakId in voucherBreakIds)
        {
            voucherCounts.TryGetValue(breakId, out var count);
            voucherCounts[breakId] = count + 1;
        }

        return ConferenceDetailResponse.FromConference(
            conference, availabilityCounts, publishedSessionCounts, voucherCounts, venueClock.UtcNow);
    }
}
