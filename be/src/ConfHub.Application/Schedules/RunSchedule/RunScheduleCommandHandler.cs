using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using MediatR;

namespace ConfHub.Application.Schedules.RunSchedule;

public sealed class RunScheduleCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<ScheduleVersion> versionRepository,
    ScheduleRunStarter runStarter,
    IScheduleRunDispatcher scheduleRunDispatcher,
    VenueClock venueClock) : IRequestHandler<RunScheduleCommand, RunScheduleResponse>
{
    public async Task<RunScheduleResponse> Handle(RunScheduleCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var nowUtc = venueClock.UtcNow;
        conference.EnsureCanSchedule(nowUtc);
        var number = await runStarter.CheckAndGetNextNumberAsync(conference.Id, nowUtc, cancellationToken);

        var method = ScheduleRunMethods.ParseOrDefault(request.Method);
        var weights = request.Weights ?? ScheduleWeights.Default;
        var newVersion = ScheduleVersion.StartRun(conference.Id, number, method, weights);
        await versionRepository.AddAsync(newVersion, cancellationToken);

        // Đưa vào hàng đợi sau khi đã lưu: job đọc bản theo Id nên bản phải có trong CSDL trước.
        scheduleRunDispatcher.Enqueue(newVersion.Id);

        return new RunScheduleResponse(newVersion.Id, newVersion.Number, newVersion.Status.ToString());
    }
}
