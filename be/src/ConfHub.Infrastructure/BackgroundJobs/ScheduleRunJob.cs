using ConfHub.Application.Schedules.ExecuteScheduleRun;
using ConfHub.Application.Schedules.FailScheduleRun;
using Hangfire;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ConfHub.Infrastructure.BackgroundJobs;

// Job Hangfire chạy một lần xếp lịch (BR65). Hangfire tạo một scope DI riêng cho mỗi lần chạy job.
public sealed class ScheduleRunJob(ISender sender, IServiceScopeFactory scopeFactory, ILogger<ScheduleRunJob> logger)
{
    // Không tự thử lại: lỗi thì bản thành Failed, chạy lại là việc của BTC (BR65).
    [AutomaticRetry(Attempts = 0)]
    public async Task RunAsync(Guid versionId, CancellationToken cancellationToken)
    {
        try
        {
            await sender.Send(new ExecuteScheduleRunCommand(versionId), cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Scheduling run {VersionId} failed.", versionId);

            // DbContext của scope này có thể đang dở dang → ghi Failed bằng một scope mới.
            await using var scope = scopeFactory.CreateAsyncScope();
            var failSender = scope.ServiceProvider.GetRequiredService<ISender>();
            await failSender.Send(new FailScheduleRunCommand(versionId), cancellationToken);
        }
    }
}
