using System.Text.Json;
using ConfHub.Application.Common.Caching;
using ConfHub.Application.PublicConferences;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace ConfHub.Infrastructure.Caching;

// Cache chương trình đã công bố trong Redis dưới dạng JSON, hết hạn tuyệt đối sau Cache:ProgramSeconds giây.
// Cache chỉ để nhanh hơn: Redis lỗi / không chạy thì ghi log cảnh báo và coi như không có cache (đọc CSDL).
public sealed class RedisProgramCache(
    IDistributedCache cache,
    IOptions<CacheOptions> options,
    ILogger<RedisProgramCache> logger) : IProgramCache
{
    public async Task<PublicProgram?> GetAsync(Guid conferenceId, CancellationToken cancellationToken)
    {
        try
        {
            var json = await cache.GetStringAsync(GetKey(conferenceId), cancellationToken);
            return json is null ? null : JsonSerializer.Deserialize<PublicProgram>(json);
        }
        catch (Exception exception) when (IsCacheFailure(exception))
        {
            logger.LogWarning(exception, "Could not read the cached program of conference {ConferenceId}.", conferenceId);
            return null;
        }
    }

    public async Task SetAsync(Guid conferenceId, PublicProgram program, CancellationToken cancellationToken)
    {
        var entryOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(options.Value.ProgramSeconds)
        };

        try
        {
            await cache.SetStringAsync(GetKey(conferenceId), JsonSerializer.Serialize(program), entryOptions, cancellationToken);
        }
        catch (Exception exception) when (IsCacheFailure(exception))
        {
            logger.LogWarning(exception, "Could not cache the program of conference {ConferenceId}.", conferenceId);
        }
    }

    public async Task RemoveAsync(Guid conferenceId, CancellationToken cancellationToken)
    {
        try
        {
            await cache.RemoveAsync(GetKey(conferenceId), cancellationToken);
        }
        catch (Exception exception) when (IsCacheFailure(exception))
        {
            // Không xóa được thì bản cũ còn tối đa Cache:ProgramSeconds giây.
            logger.LogWarning(exception, "Could not remove the cached program of conference {ConferenceId}.", conferenceId);
        }
    }

    // Đổi dạng PublicProgram thì tăng "v1" để bỏ qua dữ liệu cũ còn trong Redis.
    private static string GetKey(Guid conferenceId)
    {
        return $"program:v1:{conferenceId}";
    }

    // Lỗi kết nối / quá giờ của Redis, hoặc JSON cũ không đọc được. Lỗi khác (lập trình sai, hủy request) vẫn ném ra.
    private static bool IsCacheFailure(Exception exception)
    {
        return exception is RedisException or TimeoutException or JsonException;
    }
}
