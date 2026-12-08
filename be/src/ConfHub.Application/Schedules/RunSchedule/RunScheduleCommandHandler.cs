using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Rooms.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Schedules.RunSchedule;

public sealed class RunScheduleCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<Room> roomRepository,
    IReadRepository<Session> sessionRepository,
    IRepository<ScheduleVersion> versionRepository,
    IScheduleRunDispatcher scheduleRunDispatcher,
    VenueClock venueClock) : IRequestHandler<RunScheduleCommand, RunScheduleResponse>
{
    public async Task<RunScheduleResponse> Handle(RunScheduleCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var nowUtc = venueClock.UtcNow;
        conference.EnsureCanSchedule(nowUtc);

        var roomCount = await roomRepository.CountAsync(new RoomsByConferenceSpec(conference.Id), cancellationToken);
        if (roomCount == 0)
        {
            throw new DomainException(ScheduleErrorCodes.NoRooms, "The conference has no rooms.");
        }

        var sessionCount = await sessionRepository.CountAsync(new SessionsByConferenceSpec(conference.Id), cancellationToken);
        if (sessionCount == 0)
        {
            throw new DomainException(RegistrationErrorCodes.NoSessions, "The conference has no sessions.");
        }

        var versions = await versionRepository.ListAsync(new ScheduleVersionsByConferenceSpec(conference.Id), cancellationToken);
        var lastNumber = 0;
        var draftOrFailedCount = 0;
        foreach (var version in versions)
        {
            lastNumber = Math.Max(lastNumber, version.Number);

            // Bản Running quá hạn (máy chủ khởi động lại giữa chừng) phải ghi thành Failed trước:
            // CSDL chỉ cho mỗi hội nghị một bản Running.
            if (version.Status == ScheduleVersionStatus.Running)
            {
                if (version.GetStatus(nowUtc) != ScheduleVersionStatus.Failed)
                {
                    throw new ConflictException(ScheduleErrorCodes.ScheduleRunInProgress, "Another scheduling run is in progress.");
                }

                version.MarkFailed();
            }

            if (version.Status == ScheduleVersionStatus.Draft || version.Status == ScheduleVersionStatus.Failed)
            {
                draftOrFailedCount++;
            }
        }

        if (draftOrFailedCount >= ScheduleVersion.MaxDrafts)
        {
            throw new DomainException(ScheduleErrorCodes.TooManyDrafts, "Delete older drafts before running again.");
        }

        var method = ScheduleRunMethods.ParseOrDefault(request.Method);
        var weights = request.Weights ?? ScheduleWeights.Default;
        var newVersion = ScheduleVersion.StartRun(conference.Id, lastNumber + 1, method, weights);
        await versionRepository.AddAsync(newVersion, cancellationToken);

        // Đưa vào hàng đợi sau khi đã lưu: job đọc bản theo Id nên bản phải có trong CSDL trước.
        scheduleRunDispatcher.Enqueue(newVersion.Id);

        return new RunScheduleResponse(newVersion.Id, newVersion.Number, newVersion.Status.ToString());
    }
}
