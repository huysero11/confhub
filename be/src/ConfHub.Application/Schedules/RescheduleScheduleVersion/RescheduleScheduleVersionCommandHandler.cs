using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using FluentValidation;
using FluentValidation.Results;
using MediatR;

namespace ConfHub.Application.Schedules.RescheduleScheduleVersion;

public sealed class RescheduleScheduleVersionCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<ScheduleVersion> versionRepository,
    ScheduleRunStarter runStarter,
    IScheduleRunDispatcher scheduleRunDispatcher,
    VenueClock venueClock) : IRequestHandler<RescheduleScheduleVersionCommand, RunScheduleResponse>
{
    public async Task<RunScheduleResponse> Handle(RescheduleScheduleVersionCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var baseVersion = await versionRepository.FirstOrDefaultAsync(
            new ScheduleVersionWithItemsByIdSpec(request.VersionId), cancellationToken);
        baseVersion = ScheduleVersionAccess.EnsureInConference(baseVersion, conference.Id, request.VersionId);

        var nowUtc = venueClock.UtcNow;
        conference.EnsureCanSchedule(nowUtc);
        baseVersion.EnsureUsableAsBase(nowUtc);

        // ---------- PHIÊN GHIM ----------
        // Thư viện chỉ giữ chỗ được cho phiên đang có vị trí trong lịch gốc.
        var lockedSessionIds = new HashSet<Guid>(request.LockedSessionIds);
        foreach (var sessionId in lockedSessionIds)
        {
            var baseItem = baseVersion.FindScheduleItem(sessionId);
            if (baseItem is null || !baseItem.IsPlaced)
            {
                throw CreateValidationException(
                    "LockedSessionIds", ScheduleErrorCodes.SessionNotPlaced, "Locked sessions must be placed in the base version.");
            }
        }

        // ---------- TẠO BẢN, ĐƯA VÀO HÀNG ĐỢI ----------
        var number = await runStarter.CheckAndGetNextNumberAsync(conference.Id, nowUtc, cancellationToken);
        var newVersion = ScheduleVersion.StartReschedule(conference.Id, number, baseVersion, lockedSessionIds);
        await versionRepository.AddAsync(newVersion, cancellationToken);

        // Như chạy mới: lưu rồi mới đưa vào hàng đợi.
        scheduleRunDispatcher.Enqueue(newVersion.Id);

        return new RunScheduleResponse(newVersion.Id, newVersion.Number, newVersion.Status.ToString());
    }

    // Lỗi 400 theo trường như PlaceSession: giao diện gắn lỗi vào danh sách phiên ghim.
    private static ValidationException CreateValidationException(string propertyName, string errorCode, string message)
    {
        var failures = new List<ValidationFailure>
        {
            new(propertyName, message) { ErrorCode = errorCode }
        };
        return new ValidationException(failures);
    }
}
