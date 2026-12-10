using ConfHub.Domain.Schedules;
using ConfHub.Scheduling.Constraints;
using ConfHub.Scheduling.Evaluation;
using ConfHub.Scheduling.Objective;

namespace ConfHub.Application.Schedules;

// Kiểm lại một bản lịch đã lưu theo dữ liệu HIỆN TẠI (BR68): dựng lại lịch của thư viện từ các vị trí đã lưu,
// kiểm H1–H5 bằng ConstraintChecker và tính chỉ số bằng MetricsCalculator — cùng bộ quy tắc với thuật toán.
public static class ScheduleEvaluator
{
    public static ScheduleEvaluation Evaluate(SchedulingModel model, IEnumerable<ScheduleItem> items, ScheduleWeights weights)
    {
        var violations = new List<ScheduleViolationResponse>();
        var problem = model.Problem;
        if (problem is null)
        {
            // Chưa có phòng hoặc phiên: không có gì để kiểm (mọi vị trí đã về chưa xếp — BR78).
            return new ScheduleEvaluation(violations, new ScheduleMetricsResponse(0, 0, 0, 0, 0, 0, 0, 0, 0, null));
        }

        var (schedule, outsideSessionIds) = model.ToSchedule(items);
        foreach (var outsideSessionId in outsideSessionIds)
        {
            violations.Add(new ScheduleViolationResponse(nameof(ConstraintCode.H5), [outsideSessionId]));
        }

        // Thư viện báo H2 theo từng mốc 15 phút: hai phiên chồng nhau 45 phút ra 3 dòng giống hệt nhau.
        // Gộp lại để mỗi (mã, nhóm phiên) chỉ là một vi phạm — số vi phạm trên giao diện đúng với số chỗ cần sửa.
        var reportedKeys = new HashSet<string>();
        foreach (var violation in new ConstraintChecker(problem).Validate(schedule))
        {
            var sessionNumbers = new List<int>(violation.SessionIds);
            sessionNumbers.Sort();
            var key = violation.Code + ":" + string.Join(",", sessionNumbers);
            if (!reportedKeys.Add(key))
            {
                continue;
            }

            var sessionIds = new List<Guid>();
            foreach (var sessionNumber in violation.SessionIds)
            {
                sessionIds.Add(model.GetSessionId(sessionNumber));
            }

            violations.Add(new ScheduleViolationResponse(violation.Code.ToString(), sessionIds));
        }

        var objectiveWeights = new ObjectiveWeights(weights.Conflict, weights.Load, weights.Waste);
        var metrics = new MetricsCalculator(problem, model.InterestEntries, objectiveWeights).Calculate(schedule);
        var metricsResponse = new ScheduleMetricsResponse(
            metrics.SessionCount,
            metrics.PlacedCount,
            metrics.ConflictCount,
            metrics.LoadStdDev,
            metrics.WastedSeats,
            metrics.Objective,
            metrics.NoLossAttendeeRate,
            metrics.RoomFillRate,
            violations.Count,
            null);

        return new ScheduleEvaluation(violations, metricsResponse);
    }
}
