using Microsoft.Extensions.Configuration;

namespace ConfHub.Infrastructure.BackgroundJobs;

// Cấu hình "BackgroundJobs:Enabled" (mặc định bật) — đọc ở 2 nơi phải khớp: đăng ký DI và đăng ký job định kỳ.
public static class BackgroundJobsSettings
{
    public const string EnabledKey = "BackgroundJobs:Enabled";

    public static bool IsEnabled(IConfiguration configuration)
    {
        return configuration.GetValue(EnabledKey, true);
    }
}
