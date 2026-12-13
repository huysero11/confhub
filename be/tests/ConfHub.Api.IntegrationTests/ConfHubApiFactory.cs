using ConfHub.Api.IntegrationTests.Support;
using ConfHub.Application.Common.Email;
using ConfHub.Application.Schedules;
using ConfHub.Infrastructure.Persistence;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ConfHub.Api.IntegrationTests;

// Dựng API trong bộ nhớ cho test:
// - CSDL riêng ConfHub_ApiTest trên SQL Server của máy dev, xóa và tạo lại mỗi lần chạy test.
// - RabbitMQ thay bằng test harness của MassTransit (hàng đợi trong bộ nhớ) → không cần Docker.
// - Nạp thêm TestProbeController (controller mẫu của test) để thử cơ chế phân quyền.
// - Email thay bằng FakeEmailSender (ghi lại thay vì gửi), đồng hồ thay bằng TestClock (tua được).
// - Hangfire tắt; bộ gửi job xếp lịch thay bằng RecordingScheduleRunDispatcher (test tự chạy job).
// - Redis thay bằng cache trong bộ nhớ (mỗi host test một cache riêng) → không cần Docker.
public sealed class ConfHubApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string ConnectionString =
        "Server=127.0.0.1,1433;Database=ConfHub_ApiTest;Trusted_Connection=True;TrustServerCertificate=True";

    public FakeEmailSender EmailSender { get; } = new();

    public TestClock Clock { get; } = new();

    public RecordingScheduleRunDispatcher ScheduleRunDispatcher { get; } = new();

    public async Task InitializeAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>().Database;

        await database.EnsureDeletedAsync();
        await database.MigrateAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:ConfHub", ConnectionString);

        // Test gọi API rất nhiều lần từ cùng 1 "IP" → nới giới hạn; test rate limit tự đặt lại thấp.
        builder.UseSetting("RateLimiting:LoginPerMinute", "10000");
        builder.UseSetting("RateLimiting:RegisterPerMinute", "10000");
        builder.UseSetting("RateLimiting:EmailPerMinute", "10000");
        builder.UseSetting("RateLimiting:ResetPasswordPerMinute", "10000");

        // Test tự tạo tài khoản mình cần, không dùng tài khoản mẫu.
        builder.UseSetting("DevSeed:Enabled", "false");
        builder.UseSetting("BackgroundJobs:Enabled", "false");
        builder.UseSetting("Cache:Redis", "not-used-in-tests");

        builder.ConfigureTestServices(services =>
        {
            services.AddControllers().AddApplicationPart(typeof(TestProbeController).Assembly);
            services.AddMassTransitTestHarness();
            services.AddSingleton<IEmailSender>(EmailSender);
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<IScheduleRunDispatcher>(ScheduleRunDispatcher);
            services.RemoveAll<IDistributedCache>();
            services.AddDistributedMemoryCache();
        });
    }
}
