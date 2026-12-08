using ConfHub.Application.Schedules.RefreshConferenceStatuses;
using Hangfire;
using MediatR;

namespace ConfHub.Infrastructure.BackgroundJobs;

// Job định kỳ mỗi phút ghi trạng thái hội nghị theo thời gian (BR81).
public sealed class ConferenceStatusJob(ISender sender)
{
    // Lỗi thì để lần chạy phút sau làm lại, không xếp hàng thử lại chồng lên nhau.
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(timeoutInSeconds: 60)]
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await sender.Send(new RefreshConferenceStatusesCommand(), cancellationToken);
    }
}
