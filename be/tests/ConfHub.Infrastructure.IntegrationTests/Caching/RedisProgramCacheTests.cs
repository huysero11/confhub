using ConfHub.Application.PublicConferences;
using ConfHub.Infrastructure.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ConfHub.Infrastructure.IntegrationTests.Caching;

public sealed class RedisProgramCacheTests
{
    // Redis không chạy (cổng không có ai nghe): đọc trả null, ghi / xóa không ném lỗi → trang đọc từ CSDL.
    [Fact]
    public async Task UnreachableRedisActsAsEmptyCache()
    {
        var redisOptions = new RedisCacheOptions
        {
            Configuration = "127.0.0.1:1,abortConnect=false,connectTimeout=300,asyncTimeout=300,syncTimeout=300",
        };
        using var redisCache = new RedisCache(Options.Create(redisOptions));
        var programCache = CreateProgramCache(redisCache);
        var conferenceId = Guid.NewGuid();

        await programCache.SetAsync(conferenceId, CreateProgram(), CancellationToken.None);
        var cachedProgram = await programCache.GetAsync(conferenceId, CancellationToken.None);
        await programCache.RemoveAsync(conferenceId, CancellationToken.None);

        Assert.Null(cachedProgram);
    }

    // Ghi rồi đọc lại đúng dữ liệu; xóa xong thì không còn (dùng cache bộ nhớ thay Redis, cùng giao diện IDistributedCache).
    [Fact]
    public async Task StoredProgramCanBeReadAndRemoved()
    {
        var memoryCache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        var programCache = CreateProgramCache(memoryCache);
        var conferenceId = Guid.NewGuid();

        await programCache.SetAsync(conferenceId, CreateProgram(), CancellationToken.None);
        var cachedProgram = await programCache.GetAsync(conferenceId, CancellationToken.None);

        Assert.NotNull(cachedProgram);
        Assert.True(cachedProgram.IsScheduled);
        var placement = Assert.Single(cachedProgram.Sessions).Placement;
        Assert.Equal(new TimeOnly(9, 30), placement!.StartTime);
        Assert.Equal("P101", placement.RoomName);

        await programCache.RemoveAsync(conferenceId, CancellationToken.None);
        Assert.Null(await programCache.GetAsync(conferenceId, CancellationToken.None));
    }

    private static RedisProgramCache CreateProgramCache(IDistributedCache cache)
    {
        var cacheOptions = Options.Create(new CacheOptions { Redis = "unused", ProgramSeconds = 60 });
        return new RedisProgramCache(cache, cacheOptions, NullLogger<RedisProgramCache>.Instance);
    }

    private static PublicProgram CreateProgram()
    {
        var dayId = Guid.NewGuid();
        var placement = new ProgramPlacementResponse(dayId, new TimeOnly(9, 30), new TimeOnly(10, 30), "P101");
        var session = new ProgramSessionResponse(Guid.NewGuid(), "A", "A", null, 60, [], placement);
        return new PublicProgram(true, [], [], [session]);
    }
}
