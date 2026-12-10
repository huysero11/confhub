using MediatR;

namespace ConfHub.Application.Schedules.RescheduleScheduleVersion;

// VersionId = bản gốc. LockedSessionIds: phiên BTC chọn ghim ở hộp xếp lại (mặc định = ghim của bản gốc).
public sealed record RescheduleScheduleVersionCommand(
    Guid ConferenceId,
    Guid VersionId,
    List<Guid> LockedSessionIds) : IRequest<RunScheduleResponse>;
