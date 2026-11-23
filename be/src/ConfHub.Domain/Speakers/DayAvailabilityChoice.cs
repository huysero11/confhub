using ConfHub.Domain.Common;

namespace ConfHub.Domain.Speakers;

// Lựa chọn giờ rảnh của một ngày; Ranges chỉ có phần tử khi Mode = Ranges.
public sealed record DayAvailabilityChoice(Guid DayId, AvailabilityMode Mode, IReadOnlyList<TimeRange> Ranges);
