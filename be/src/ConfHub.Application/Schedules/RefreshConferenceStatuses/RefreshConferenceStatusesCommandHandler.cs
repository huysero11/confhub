using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using MediatR;

namespace ConfHub.Application.Schedules.RefreshConferenceStatuses;

public sealed class RefreshConferenceStatusesCommandHandler(
    IRepository<Conference> conferenceRepository,
    VenueClock venueClock) : IRequestHandler<RefreshConferenceStatusesCommand>
{
    public async Task Handle(RefreshConferenceStatusesCommand request, CancellationToken cancellationToken)
    {
        var nowUtc = venueClock.UtcNow;
        var today = venueClock.Today;
        var conferences = await conferenceRepository.ListAsync(
            new ConferencesDueForStatusRefreshSpec(nowUtc, today), cancellationToken);

        // Spec chỉ lấy hội nghị cần đổi trạng thái → không có thì khỏi lưu.
        if (conferences.Count == 0)
        {
            return;
        }

        foreach (var conference in conferences)
        {
            conference.RefreshStatus(nowUtc, today);
        }

        await conferenceRepository.SaveChangesAsync(cancellationToken);
    }
}
