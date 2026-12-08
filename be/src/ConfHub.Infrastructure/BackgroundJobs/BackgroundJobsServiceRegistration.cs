using ConfHub.Application.Schedules;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ConfHub.Infrastructure.BackgroundJobs;

// Hangfire: hàng đợi lưu trong SQL Server (cùng CSDL, schema HangFire tự tạo khi khởi động) và
// một Hangfire server chạy chung tiến trình API. Dùng cho việc tốn thời gian / theo lịch (PROJECT.md mục 8).
internal static class BackgroundJobsServiceRegistration
{
    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services, IConfiguration configuration)
    {
        // Test tắt Hangfire (không cần bảng, không chạy server nền) và tự đăng ký IScheduleRunDispatcher giả.
        if (!BackgroundJobsSettings.IsEnabled(configuration))
        {
            return services;
        }

        var connectionString = configuration.GetConnectionString("ConfHub")
            ?? throw new InvalidOperationException("Connection string 'ConfHub' is not configured.");
        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(connectionString, new SqlServerStorageOptions { PrepareSchemaIfNecessary = true }));
        services.AddHangfireServer();

        services.AddScoped<IScheduleRunDispatcher, HangfireScheduleRunDispatcher>();
        services.AddScoped<ScheduleRunJob>();
        services.AddScoped<ConferenceStatusJob>();

        return services;
    }
}
