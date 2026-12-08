using MediatR;

namespace ConfHub.Application.Schedules.ExecuteScheduleRun;

// Job Hangfire gửi command này (không có người gọi — không dùng ICurrentUser).
public sealed record ExecuteScheduleRunCommand(Guid VersionId) : IRequest;
