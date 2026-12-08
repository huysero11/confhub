using Hangfire;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ConfHub.Infrastructure.BackgroundJobs;

public static class BackgroundJobsApplicationExtensions
{
    // Đăng ký job định kỳ và bảng điều khiển /hangfire (chỉ Development, chỉ truy cập từ chính máy chạy API).
    public static WebApplication UseBackgroundJobs(this WebApplication app)
    {
        if (!BackgroundJobsSettings.IsEnabled(app.Configuration))
        {
            return app;
        }

        var recurringJobs = app.Services.GetRequiredService<IRecurringJobManager>();
        recurringJobs.AddOrUpdate<ConferenceStatusJob>(
            "conference-status",
            job => job.RunAsync(CancellationToken.None),
            Cron.Minutely());

        // FallbackPolicy bắt đăng nhập mọi endpoint → bảng điều khiển phải AllowAnonymous;
        // Hangfire tự chặn request không đến từ máy cục bộ (LocalRequestsOnlyAuthorizationFilter).
        if (app.Environment.IsDevelopment())
        {
            app.MapHangfireDashboard("/hangfire").AllowAnonymous();
        }

        return app;
    }
}
