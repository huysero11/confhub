namespace ConfHub.Application.ServiceItems;

// Một suất trong một khung nghỉ, hiện cho người tham dự (không có giá: đó là tiền BTC trả nhà cung cấp).
public sealed record MealResponse(
    Guid BreakId,
    DateOnly Date,
    string BreakName,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string NameVi,
    string NameEn,
    bool IsServiceOptional);
