using System.Net;
using System.Text.Json;
using ConfHub.Api.IntegrationTests.Support;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Schedules.ExecuteScheduleRun;
using ConfHub.Application.Schedules.RefreshConferenceStatuses;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static ConfHub.Api.IntegrationTests.Support.ConferenceApiDriver;

namespace ConfHub.Api.IntegrationTests.Schedules;

// T5.1: chạy xếp lịch nền (UC15), xem bản lịch kiểm lại khi đọc (UC16, BR68), xóa bản, xóa phòng khi đã có lịch
// (BR78), job trạng thái hội nghị (BR81).
[Collection(ApiCollectionDefinition.Name)]
public sealed class ScheduleApiTests : IDisposable
{
    private readonly TestClock _clock;
    private readonly WebApplicationFactory<Program> _webFactory;
    private readonly HttpClient _client;
    private readonly ConferenceApiDriver _api;
    private readonly RecordingScheduleRunDispatcher _dispatcher;

    // Giờ nghiệp vụ 05/11/2026 như T4.1; đồng hồ dùng chung cho VenueClock và CreatedAt (AuditInterceptor)
    // để tua qua giới hạn 10 phút của bản đang chạy.
    public ScheduleApiTests(ConfHubApiFactory factory)
    {
        _clock = new TestClock(new DateTimeOffset(2026, 11, 5, 3, 0, 0, TimeSpan.Zero));
        var venueClock = new VenueClock(_clock, TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"));
        _webFactory = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(_clock);
            services.AddSingleton(venueClock);
        }));
        _client = _webFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        _api = new ConferenceApiDriver(factory, _client);
        _dispatcher = factory.ScheduleRunDispatcher;
    }

    public void Dispose()
    {
        _client.Dispose();
        _webFactory.Dispose();
    }

    // ---------- CHẠY (UC15) ----------

    // Chưa đóng đăng ký → 422; đã đóng nhưng chưa có phòng → NoRooms; BTC khác → 404; người tham dự → 403.
    [Fact]
    public async Task RunChecksConferenceAndCaller()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        await CreateSessionAsync(owner.Token, conferenceId, "A", 60);
        await AssertProblemAsync(await RunAsync(owner.Token, conferenceId), HttpStatusCode.UnprocessableEntity, "InvalidConferenceStatus");

        await OpenAndCloseRegistrationAsync(owner.Token, conferenceId);
        await AssertProblemAsync(await RunAsync(owner.Token, conferenceId), HttpStatusCode.UnprocessableEntity, "NoRooms");

        var other = await _api.CreateAccountAsync(RoleCodes.Organizer);
        await AssertProblemAsync(await RunAsync(other.Token, conferenceId), HttpStatusCode.NotFound, "NotFound");
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await AssertProblemAsync(await RunAsync(attendee.Token, conferenceId), HttpStatusCode.Forbidden, "Forbidden");
    }

    // 202 + bản Running → job chạy → bản Draft: mọi phiên có ngày, giờ, phòng; chỉ số; không vi phạm.
    [Fact]
    public async Task RunCreatesDraftWithPlacements()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var setup = await CreateClosedConferenceAsync(owner.Token);

        var runResponse = await RunAsync(owner.Token, setup.ConferenceId, new { method = "LocalSearch" });
        Assert.Equal(HttpStatusCode.Accepted, runResponse.StatusCode);
        var run = await ReadJsonAsync(runResponse);
        var versionId = run.GetProperty("id").GetGuid();
        Assert.Equal(1, run.GetProperty("number").GetInt32());
        Assert.Equal("Running", run.GetProperty("status").GetString());
        Assert.Contains(versionId, _dispatcher.VersionIds);

        var running = await GetVersionAsync(owner.Token, setup.ConferenceId, versionId);
        Assert.Equal("Running", running.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, running.GetProperty("metrics").ValueKind);

        await ExecuteAsync(versionId);

        var draft = await GetVersionAsync(owner.Token, setup.ConferenceId, versionId);
        Assert.Equal("Draft", draft.GetProperty("status").GetString());
        Assert.Equal("LocalSearch", draft.GetProperty("method").GetString());
        Assert.Equal(2, draft.GetProperty("days").GetArrayLength());
        Assert.Equal(2, draft.GetProperty("rooms").GetArrayLength());
        Assert.Empty(draft.GetProperty("violations").EnumerateArray());
        var metrics = draft.GetProperty("metrics");
        Assert.Equal(3, metrics.GetProperty("sessionCount").GetInt32());
        Assert.Equal(3, metrics.GetProperty("placedCount").GetInt32());
        foreach (var item in draft.GetProperty("items").EnumerateArray())
        {
            var placement = item.GetProperty("placement");
            Assert.Contains(placement.GetProperty("roomId").GetGuid(), setup.RoomIds);
            Assert.False(item.GetProperty("isNew").GetBoolean());
        }

        var list = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, VersionsPath(setup.ConferenceId), owner.Token));
        var listItem = Assert.Single(list.GetProperty("items").EnumerateArray());
        Assert.Equal(3, listItem.GetProperty("placedCount").GetInt32());
        Assert.Equal(0.7, listItem.GetProperty("weights").GetProperty("conflict").GetDouble());
        Assert.Equal(JsonValueKind.Null, list.GetProperty("runningVersionId").ValueKind);
    }

    // Phiên thêm sau lần chạy hiện "isNew" ở cột chưa xếp (BR67); bản cũ vẫn đọc được.
    [Fact]
    public async Task SessionAddedAfterRunIsNew()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var setup = await CreateClosedConferenceAsync(owner.Token);
        var versionId = await RunAndExecuteAsync(owner.Token, setup.ConferenceId);

        var newSessionId = await CreateSessionAsync(owner.Token, setup.ConferenceId, "Mới", 60);

        var detail = await GetVersionAsync(owner.Token, setup.ConferenceId, versionId);
        var newItem = FindItem(detail, newSessionId);
        Assert.True(newItem.GetProperty("isNew").GetBoolean());
        Assert.Equal(JsonValueKind.Null, newItem.GetProperty("placement").ValueKind);
        Assert.Equal(4, detail.GetProperty("metrics").GetProperty("sessionCount").GetInt32());
    }

    // Mỗi lúc một lần chạy (409); quá 10 phút thì bản cũ thành Failed và chạy lại được, số bản tăng dần.
    [Fact]
    public async Task OnlyOneRunAtATime()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var setup = await CreateClosedConferenceAsync(owner.Token);
        var first = await ReadJsonAsync(await RunAsync(owner.Token, setup.ConferenceId));
        var firstId = first.GetProperty("id").GetGuid();

        await AssertProblemAsync(await RunAsync(owner.Token, setup.ConferenceId), HttpStatusCode.Conflict, "ScheduleRunInProgress");

        _clock.Advance(TimeSpan.FromMinutes(10));
        var second = await ReadJsonAsync(await RunAsync(owner.Token, setup.ConferenceId));
        Assert.Equal(2, second.GetProperty("number").GetInt32());

        var failed = await GetVersionAsync(owner.Token, setup.ConferenceId, firstId);
        Assert.Equal("Failed", failed.GetProperty("status").GetString());

        // Job của bản đã Failed đến muộn thì không ghi đè.
        await ExecuteAsync(firstId);
        failed = await GetVersionAsync(owner.Token, setup.ConferenceId, firstId);
        Assert.Equal("Failed", failed.GetProperty("status").GetString());
    }

    [Fact]
    public async Task RunValidatesMethodAndWeights()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var setup = await CreateClosedConferenceAsync(owner.Token);

        await AssertValidationCodeAsync(await RunAsync(owner.Token, setup.ConferenceId, new { method = "Reschedule" }), "ScheduleMethod");
        var badWeights = new { weights = new { conflict = 0.5, load = 0.2, waste = 0.1 } };
        await AssertValidationCodeAsync(await RunAsync(owner.Token, setup.ConferenceId, badWeights), "WeightSum");
    }

    // ---------- XÓA BẢN ----------

    // Bản đang chạy không xóa được; bản nháp xóa được, sau đó 404.
    [Fact]
    public async Task DeleteOnlyDraftOrFailedVersion()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var setup = await CreateClosedConferenceAsync(owner.Token);
        var run = await ReadJsonAsync(await RunAsync(owner.Token, setup.ConferenceId));
        var versionId = run.GetProperty("id").GetGuid();
        var versionPath = $"{VersionsPath(setup.ConferenceId)}/{versionId}";

        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Delete, versionPath, owner.Token), HttpStatusCode.UnprocessableEntity, "VersionNotDeletable");

        await ExecuteAsync(versionId);
        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, versionPath, owner.Token));
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, versionPath, owner.Token), HttpStatusCode.NotFound, "NotFound");
    }

    // ---------- DỮ LIỆU G3 ĐỔI (BR78) ----------

    // Xóa phòng / ngày đang có phiên trong bản lịch: không lỗi khóa ngoại, phiên ở đó về chưa xếp kèm lý do.
    [Fact]
    public async Task DeletingRoomAndDayUnplacesSessions()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var setup = await CreateClosedConferenceAsync(owner.Token);
        var versionId = await RunAndExecuteAsync(owner.Token, setup.ConferenceId);

        var detail = await GetVersionAsync(owner.Token, setup.ConferenceId, versionId);
        var firstItem = detail.GetProperty("items")[0];
        var roomId = firstItem.GetProperty("placement").GetProperty("roomId").GetGuid();
        var sessionId = firstItem.GetProperty("sessionId").GetGuid();

        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, $"{ManagePath}/{setup.ConferenceId}/rooms/{roomId}", owner.Token));

        detail = await GetVersionAsync(owner.Token, setup.ConferenceId, versionId);
        var unplaced = FindItem(detail, sessionId);
        Assert.Equal(JsonValueKind.Null, unplaced.GetProperty("placement").ValueKind);
        Assert.Equal(1, unplaced.GetProperty("unplacedReason").GetProperty("RoomRemoved").GetInt32());

        // Xóa ngày đầu (hội nghị còn ngày 2): phiên trong ngày đó về chưa xếp, không còn vị trí nào ở ngày đã xóa.
        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, $"{ManagePath}/{setup.ConferenceId}/days/{setup.DayIds[0]}", owner.Token));

        detail = await GetVersionAsync(owner.Token, setup.ConferenceId, versionId);
        Assert.Single(detail.GetProperty("days").EnumerateArray());
        foreach (var item in detail.GetProperty("items").EnumerateArray())
        {
            var placement = item.GetProperty("placement");
            if (placement.ValueKind != JsonValueKind.Null)
            {
                Assert.Equal(detail.GetProperty("days")[0].GetProperty("id").GetGuid(), placement.GetProperty("dayId").GetGuid());
            }
        }
    }

    // Xóa phiên đang có trong bản lịch: CSDL xóa luôn vị trí của phiên.
    [Fact]
    public async Task DeletingSessionRemovesItsPlacement()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var setup = await CreateClosedConferenceAsync(owner.Token);
        var versionId = await RunAndExecuteAsync(owner.Token, setup.ConferenceId);

        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, $"{ManagePath}/{setup.ConferenceId}/sessions/{setup.SessionIds[0]}", owner.Token));

        var detail = await GetVersionAsync(owner.Token, setup.ConferenceId, versionId);
        Assert.Equal(2, detail.GetProperty("items").GetArrayLength());
        Assert.Equal(2, detail.GetProperty("metrics").GetProperty("placedCount").GetInt32());
    }

    // ---------- JOB TRẠNG THÁI (BR81) ----------

    // Qua hạn đăng ký → job ghi RegistrationClosed; qua ngày cuối → Finished.
    // Đọc cột Status trong CSDL (không qua API): API tự tính trạng thái hiệu lực nên không chứng minh job đã ghi,
    // và token cũ đã hết hạn sau khi tua đồng hồ.
    [Fact]
    public async Task StatusJobClosesAndFinishesConferences()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        await CreateSessionAsync(owner.Token, conferenceId, "A", 60);
        await _api.CreateTicketTypeAsync(owner.Token, conferenceId, "Vé thường", 0m, 10);
        await _api.OpenRegistrationAsync(owner.Token, conferenceId, "2026-12-01T23:59:00+07:00");

        _clock.Advance(TimeSpan.FromDays(27));
        await RefreshStatusesAsync();
        Assert.Equal(ConferenceStatus.RegistrationClosed, await GetStoredStatusAsync(conferenceId));

        // 03–04/12/2026 → sang 05/12 (giờ nơi tổ chức) là đã kết thúc.
        _clock.Advance(TimeSpan.FromDays(4));
        await RefreshStatusesAsync();
        Assert.Equal(ConferenceStatus.Finished, await GetStoredStatusAsync(conferenceId));
    }

    // ---------- HELPER ----------
    private static string VersionsPath(Guid conferenceId)
    {
        return $"{ManagePath}/{conferenceId}/schedule-versions";
    }

    private static JsonElement FindItem(JsonElement detail, Guid sessionId)
    {
        foreach (var item in detail.GetProperty("items").EnumerateArray())
        {
            if (item.GetProperty("sessionId").GetGuid() == sessionId)
            {
                return item;
            }
        }

        throw new InvalidOperationException("Session not found in schedule version.");
    }

    private async Task<HttpResponseMessage> RunAsync(string token, Guid conferenceId, object? body = null)
    {
        return await _api.SendAsync(HttpMethod.Post, VersionsPath(conferenceId), token, body ?? new { });
    }

    private async Task<JsonElement> GetVersionAsync(string token, Guid conferenceId, Guid versionId)
    {
        return await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{VersionsPath(conferenceId)}/{versionId}", token));
    }

    // Chạy job như Hangfire: scope DI riêng, gửi đúng command của job.
    private async Task ExecuteAsync(Guid versionId)
    {
        await using var scope = _webFactory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ExecuteScheduleRunCommand(versionId));
    }

    private async Task<Guid> RunAndExecuteAsync(string token, Guid conferenceId)
    {
        var run = await ReadJsonAsync(await RunAsync(token, conferenceId));
        var versionId = run.GetProperty("id").GetGuid();
        await ExecuteAsync(versionId);
        return versionId;
    }

    private async Task RefreshStatusesAsync()
    {
        await using var scope = _webFactory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RefreshConferenceStatusesCommand());
    }

    private async Task<ConferenceStatus> GetStoredStatusAsync(Guid conferenceId)
    {
        await using var scope = _webFactory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        var conference = await dbContext.Set<Conference>().AsNoTracking().SingleAsync(stored => stored.Id == conferenceId);
        return conference.Status;
    }

    private async Task<Guid> CreateSessionAsync(string token, Guid conferenceId, string title, int durationMinutes)
    {
        var body = new { titleVi = title, titleEn = title, durationMinutes };
        return await _api.CreateSessionAsync(token, conferenceId, body);
    }

    private async Task OpenAndCloseRegistrationAsync(string token, Guid conferenceId)
    {
        await _api.CreateTicketTypeAsync(token, conferenceId, "Vé thường", 0m, 10);
        await _api.OpenRegistrationAsync(token, conferenceId, "2026-12-01T23:59:00+07:00");
        await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, $"{ManagePath}/{conferenceId}/registration/close", token));
    }

    // Hội nghị 03–04/12, 2 phòng, 3 phiên, đã đóng đăng ký → chạy xếp lịch được.
    private async Task<ClosedConference> CreateClosedConferenceAsync(string token)
    {
        var conferenceId = await _api.CreateConferenceAsync(token);
        var roomIds = new List<Guid>();
        foreach (var (name, capacity) in new[] { ("P101", 100), ("P102", 60) })
        {
            var roomResponse = await _api.SendAsync(HttpMethod.Post, $"{ManagePath}/{conferenceId}/rooms", token, new { name, capacity });
            roomIds.Add(await ReadCreatedIdAsync(roomResponse));
        }

        var sessionIds = new List<Guid>
        {
            await CreateSessionAsync(token, conferenceId, "A", 60),
            await CreateSessionAsync(token, conferenceId, "B", 90),
            await CreateSessionAsync(token, conferenceId, "C", 45),
        };
        await OpenAndCloseRegistrationAsync(token, conferenceId);
        var dayIds = await _api.GetDayIdsAsync(token, conferenceId);

        return new ClosedConference(conferenceId, roomIds, sessionIds, dayIds);
    }

    private sealed record ClosedConference(Guid ConferenceId, List<Guid> RoomIds, List<Guid> SessionIds, List<Guid> DayIds);
}
