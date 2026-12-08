using ConfHub.Domain.Schedules;
using ConfHub.Scheduling.Constraints;
using ConfHub.Scheduling.Evaluation;
using ConfHub.Scheduling.Objective;
using ConfHub.Scheduling.Solution;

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
            return new ScheduleEvaluation(violations, new ScheduleMetricsResponse(0, 0, 0, 0, 0, 0, 0, 0, 0));
        }

        var schedule = new Schedule();
        foreach (var item in items)
        {
            if (!item.IsPlaced || !model.TryGetSessionNumber(item.SessionId, out var sessionNumber))
            {
                continue;
            }

            var slotIndex = model.FindSlotIndex(item.ConferenceDayId!.Value, item.StartTime!.Value);
            if (slotIndex is null || !model.TryGetRoomNumber(item.RoomId!.Value, out var roomNumber))
            {
                // Giờ đã lưu không còn là mốc của bài toán (đổi giờ ngày, thêm khung nghỉ) → vi phạm H5, không đưa vào lịch.
                violations.Add(new ScheduleViolationResponse(nameof(ConstraintCode.H5), [item.SessionId]));
                continue;
            }

            schedule.Place(sessionNumber, slotIndex.Value, roomNumber);
        }

        foreach (var violation in new ConstraintChecker(problem).Validate(schedule))
        {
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
            violations.Count);

        return new ScheduleEvaluation(violations, metricsResponse);
    }
}
