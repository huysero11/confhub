using ConfHub.Application.Schedules;
using Hangfire;

namespace ConfHub.Infrastructure.BackgroundJobs;

public sealed class HangfireScheduleRunDispatcher(IBackgroundJobClient backgroundJobClient) : IScheduleRunDispatcher
{
    public void Enqueue(Guid versionId)
    {
        backgroundJobClient.Enqueue<ScheduleRunJob>(job => job.RunAsync(versionId, CancellationToken.None));
    }
}
