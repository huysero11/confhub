namespace ConfHub.Application.Schedules;

// Dải chỉ số dưới thanh công cụ trang Lịch = các chỉ số của chương đánh giá (PROJECT.md mục 7, 9).
// DisruptedCount: số phiên bị dời so với bản gốc (D — BR79); null khi bản không có bản gốc.
public sealed record ScheduleMetricsResponse(
    int SessionCount,
    int PlacedCount,
    int ConflictCount,
    double LoadStdDev,
    int WastedSeats,
    double Objective,
    double NoLossAttendeeRate,
    double RoomFillRate,
    int ViolationCount,
    int? DisruptedCount);
