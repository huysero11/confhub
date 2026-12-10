using System.Diagnostics;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using ConfHub.Scheduling.Objective;
using ConfHub.Scheduling.Problem;
using ConfHub.Scheduling.Rescheduling;
using ConfHub.Scheduling.Solution;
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
        SchedulingResult result;
        HashSet<int>? lockedSessionNumbers = null;
        if (version.Method == ScheduleMethod.Reschedule)
        {
            (result, lockedSessionNumbers) = RunReschedule(model, problem, version.Items, objectiveWeights);
        }
        else
        {
            result = ScheduleRunMethods.Run(problem, version.Method, objectiveWeights);
        }

        stopwatch.Stop();

        // Chỉ số lưu là f (không cộng phạt xáo trộn của xếp lại) để so sánh được mọi bản.
        var objectiveResult = new ObjectiveCalculator(problem, objectiveWeights).Evaluate(result.Schedule);
        var score = new ScheduleScore(
            objectiveResult.ConflictCount,
            objectiveResult.LoadStdDev,
            objectiveResult.WastedSeats,
            objectiveResult.Value);
        version.Complete(model.ToItems(result, lockedSessionNumbers), score, (int)stopwatch.ElapsedMilliseconds);

        await versionRepository.SaveChangesAsync(cancellationToken);
    }

    // ---------- XẾP LẠI (BR79) ----------
    // Helper của Handle (cùng lớp): xếp lại từ các vị trí đã chép của bản gốc (StartReschedule).
    // Trả lịch mới + các phiên còn giữ ghim: ghim hết hợp lệ thì thư viện gỡ ra (DisplacedSessions) và phiên mất ghim.
    private static (SchedulingResult Result, HashSet<int> LockedSessionNumbers) RunReschedule(
        SchedulingModel model,
        SchedulingProblem problem,
        IReadOnlyCollection<ScheduleItem> baseItems,
        ObjectiveWeights weights)
    {
        // Vị trí không còn là mốc của bài toán (đổi giờ ngày, thêm khung nghỉ) không vào lịch gốc → thư viện xếp lại.
        var (baseSchedule, _) = model.ToSchedule(baseItems);

        // Thư viện chỉ nhận ghim của phiên đang có trong lịch gốc.
        var lockedSessionNumbers = new HashSet<int>();
        foreach (var item in baseItems)
        {
            if (item.IsLocked
                && model.TryGetSessionNumber(item.SessionId, out var sessionNumber)
                && baseSchedule.IsPlaced(sessionNumber))
            {
                lockedSessionNumbers.Add(sessionNumber);
            }
        }

        var rescheduleResult = new Rescheduler(problem, null, weights).Run(baseSchedule, lockedSessionNumbers);
        foreach (var displacedSession in rescheduleResult.DisplacedSessions)
        {
            lockedSessionNumbers.Remove(displacedSession.SessionId);
        }

        var result = new SchedulingResult(rescheduleResult.Schedule, rescheduleResult.UnplacedSessions);
        return (result, lockedSessionNumbers);
    }
}
