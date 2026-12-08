using System.Diagnostics;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using ConfHub.Scheduling.Objective;
using MediatR;

namespace ConfHub.Application.Schedules.ExecuteScheduleRun;

public sealed class ExecuteScheduleRunCommandHandler(
    IRepository<ScheduleVersion> versionRepository,
    IReadRepository<Conference> conferenceRepository,
    SchedulingInputLoader inputLoader) : IRequestHandler<ExecuteScheduleRunCommand>
{
    public async Task Handle(ExecuteScheduleRunCommand request, CancellationToken cancellationToken)
    {
        var version = await versionRepository.FirstOrDefaultAsync(
            new ScheduleVersionWithItemsByIdSpec(request.VersionId), cancellationToken);

        // Bản đã bị xóa / đã quá hạn và bị ghi Failed trong lúc chờ hàng đợi → không chạy nữa.
        if (version is null || version.Status != ScheduleVersionStatus.Running)
        {
            return;
        }

        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(version.ConferenceId), cancellationToken)
            ?? throw new InvalidOperationException("The conference of the schedule version no longer exists.");

        var input = await inputLoader.LoadAsync(conference, cancellationToken);
        var model = SchedulingModel.Build(input);
        var problem = model.Problem
            ?? throw new InvalidOperationException("The conference has no rooms or sessions to schedule.");

        var objectiveWeights = new ObjectiveWeights(version.ConflictWeight, version.LoadWeight, version.WasteWeight);
        var stopwatch = Stopwatch.StartNew();
        var result = ScheduleRunMethods.Run(problem, version.Method, objectiveWeights);
        stopwatch.Stop();

        var objectiveResult = new ObjectiveCalculator(problem, objectiveWeights).Evaluate(result.Schedule);
        var score = new ScheduleScore(
            objectiveResult.ConflictCount,
            objectiveResult.LoadStdDev,
            objectiveResult.WastedSeats,
            objectiveResult.Value);
        version.Complete(model.ToItems(result), score, (int)stopwatch.ElapsedMilliseconds);

        await versionRepository.SaveChangesAsync(cancellationToken);
    }
}
