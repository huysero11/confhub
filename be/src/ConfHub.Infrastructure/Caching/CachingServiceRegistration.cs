using ConfHub.Application.Common.Caching;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ConfHub.Infrastructure.Caching;

// Redis làm IDistributedCache (cache dùng chung giữa các instance API). Options pattern + ValidateOnStart: thiếu chuỗi
// kết nối thì báo ngay khi khởi động.
internal static class CachingServiceRegistration
{
    public static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CacheOptions>()
            .Bind(configuration.GetSection(CacheOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Chuỗi kết nối lấy từ CacheOptions đã kiểm, không đọc thẳng configuration lần nữa.
        services.AddStackExchangeRedisCache(_ => { });
        services.AddOptions<RedisCacheOptions>()
            .Configure<IOptions<CacheOptions>>((redisOptions, cacheOptions) =>
            {
                redisOptions.Configuration = cacheOptions.Value.Redis;
                redisOptions.InstanceName = "confhub:";
            });

        services.AddSingleton<IProgramCache, RedisProgramCache>();
        return services;
    }
}
