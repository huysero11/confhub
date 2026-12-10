using System.Net;
using System.Text.Json;
using ConfHub.Api.IntegrationTests.Support;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Schedules.ExecuteScheduleRun;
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

// T5.4: xếp lại (UC19 — BR79), Finished chỉ xem (BR82), số phiên bị ảnh hưởng khi xóa phòng / ngày (BR78),
// duyệt sau khi công bố (BR76).
[Collection(ApiCollectionDefinition.Name)]
public sealed class ScheduleRescheduleApiTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _webFactory;
    private readonly HttpClient _client;
    private readonly ConferenceApiDriver _api;

    // Giờ nghiệp vụ 05/11/2026 như ScheduleEditApiTests.
    public ScheduleRescheduleApiTests(ConfHubApiFactory factory)
    {
        var clock = new TestClock(new DateTimeOffset(2026, 11, 5, 3, 0, 0, TimeSpan.Zero));
        var venueClock = new VenueClock(clock, TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"));
        _webFactory = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton(venueClock);
        }));
        _client = _webFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        _api = new ConferenceApiDriver(factory, _client);
    }

    public void Dispose()
    {
        _client.Dispose();
        _webFactory.Dispose();
    }

    // ---------- XẾP LẠI (BR79) ----------

    // Đã công bố A, B 09:00 ngày 1, C 09:00 ngày 2; thêm khung nghỉ 09:00–10:00 ngày 1 → A, B hết hợp lệ.
    // Xếp lại ghim C: C giữ chỗ + ghim; A, B bị dời, có vị trí cũ; bản mới hết vi phạm.
    [Fact]
    public async Task RescheduleKeepsPinnedSessionAndReportsMovedOnes()
    {
        var setup = await CreatePublishedAsync();
        var breakBody = new { name = "Họp", startTime = "09:00", endTime = "10:00" };
        var breakResponse = await _api.SendAsync(
            HttpMethod.Post, $"{ManagePath}/{setup.ConferenceId}/days/{setup.DayIds[0]}/breaks", setup.Owner.Token, breakBody);
        Assert.Equal(HttpStatusCode.Created, breakResponse.StatusCode);
        var published = await GetVersionAsync(setup, setup.VersionId);
        Assert.Equal(2, published.GetProperty("violations").GetArrayLength());

        var run = await ReadJsonAsync(await RescheduleAsync(setup, setup.VersionId, [setup.SessionC]));

        Assert.Equal("Running", run.GetProperty("status").GetString());
        var newVersionId = run.GetProperty("id").GetGuid();
        var list = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, VersionsPath(setup.ConferenceId), setup.Owner.Token));
        Assert.Equal(newVersionId, list.GetProperty("runningVersionId").GetGuid());
        Assert.Equal(0, FindVersion(list, newVersionId).GetProperty("placedCount").GetInt32());

        await ExecuteAsync(newVersionId);
        var detail = await GetVersionAsync(setup, newVersionId);

        Assert.Equal("Draft", detail.GetProperty("status").GetString());
        Assert.Equal("Reschedule", detail.GetProperty("method").GetString());
        Assert.Equal(setup.VersionId, detail.GetProperty("baseVersionId").GetGuid());
        Assert.Equal(1, detail.GetProperty("baseNumber").GetInt32());
        Assert.Empty(detail.GetProperty("violations").EnumerateArray());
        Assert.Equal(2, detail.GetProperty("metrics").GetProperty("disruptedCount").GetInt32());

        var itemC = FindItem(detail, setup.SessionC);
        Assert.True(itemC.GetProperty("isLocked").GetBoolean());
        Assert.Equal("09:00", itemC.GetProperty("placement").GetProperty("startTime").GetString());
        Assert.Equal(setup.DayIds[1], itemC.GetProperty("placement").GetProperty("dayId").GetGuid());
        Assert.Equal(JsonValueKind.Null, itemC.GetProperty("basePlacement").ValueKind);
        foreach (var movedSessionId in new[] { setup.SessionA, setup.SessionB })
        {
            var item = FindItem(detail, movedSessionId);
            Assert.Equal(JsonValueKind.Object, item.GetProperty("placement").ValueKind);
            var basePlacement = item.GetProperty("basePlacement");
            Assert.Equal("09:00", basePlacement.GetProperty("startTime").GetString());
            Assert.Equal(setup.DayIds[0], basePlacement.GetProperty("dayId").GetGuid());
        }

        // Bản không có bản gốc: không có số phiên bị dời.
        Assert.Equal(JsonValueKind.Null, published.GetProperty("metrics").GetProperty("disruptedCount").ValueKind);
    }

    // Phiên ghim không có vị trí trong bản gốc → 400; bản gốc đang chạy → 422; đang có lần chạy khác → 409.
    [Fact]
    public async Task RescheduleRejectsInvalidRequests()
    {
        var setup = await CreatePublishedAsync();

        await AssertValidationCodeAsync(await RescheduleAsync(setup, setup.VersionId, [Guid.NewGuid()]), "SessionNotPlaced");
        await AssertProblemAsync(await RescheduleAsync(setup, Guid.NewGuid(), []), HttpStatusCode.NotFound, "NotFound");

        var run = await ReadJsonAsync(await _api.SendAsync(HttpMethod.Post, VersionsPath(setup.ConferenceId), setup.Owner.Token, new { }));
        var runningVersionId = run.GetProperty("id").GetGuid();

        await AssertProblemAsync(
            await RescheduleAsync(setup, runningVersionId, []), HttpStatusCode.UnprocessableEntity, "InvalidBaseVersion");
        await AssertProblemAsync(
            await RescheduleAsync(setup, setup.VersionId, []), HttpStatusCode.Conflict, "ScheduleRunInProgress");
    }

    // ---------- FINISHED CHỈ XEM (BR82) ----------

    // Sửa của BTC, diễn giả, người tham dự → 422 ConferenceFinished; xem vẫn được.
    [Fact]
    public async Task FinishedConferenceIsReadOnly()
    {
        var setup = await CreatePublishedAsync();
        await MarkFinishedAsync(setup.ConferenceId);
        var token = setup.Owner.Token;
        var conferencePath = $"{ManagePath}/{setup.ConferenceId}";

        await AssertFinishedAsync(await _api.SendAsync(HttpMethod.Post, $"{conferencePath}/rooms", token, new { name = "P999", capacity = 10 }));
        await AssertFinishedAsync(await _api.SendAsync(
            HttpMethod.Post, $"{conferencePath}/days/{setup.DayIds[0]}/breaks", token, new { name = "Họp", startTime = "09:00", endTime = "10:00" }));
        await AssertFinishedAsync(await _api.SendAsync(
            HttpMethod.Post, $"{conferencePath}/registrations/approve", token, new { registrationIds = new[] { Guid.NewGuid() } }));
        await AssertFinishedAsync(await _api.SendAsync(HttpMethod.Post, VersionsPath(setup.ConferenceId), token, new { }));
        await AssertFinishedAsync(await RescheduleAsync(setup, setup.VersionId, []));
        await AssertFinishedAsync(await _api.SendAsync(
            HttpMethod.Put, $"/api/me/speaking/sessions/{setup.SessionA}", setup.Speaker.Token, new { response = "Declined" }));
        await AssertFinishedAsync(await _api.SendAsync(
            HttpMethod.Put, $"/api/me/registrations/{setup.ConferenceId}/interests", setup.Attendee.Token, new { sessionIds = new[] { setup.SessionA } }));

        await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{conferencePath}/rooms", token));
        Assert.Equal("Published", (await GetVersionAsync(setup, setup.VersionId)).GetProperty("status").GetString());
    }

    // ---------- SỐ PHIÊN BỊ ẢNH HƯỞNG (BR78), DUYỆT SAU CÔNG BỐ (BR76) ----------

    // Bản công bố: P101 có A + C, P102 có B; ngày 1 có A + B, ngày 2 có C.
    [Fact]
    public async Task RoomsAndDaysCountPublishedSessions()
    {
        var setup = await CreatePublishedAsync();
        var conferencePath = $"{ManagePath}/{setup.ConferenceId}";

        var rooms = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{conferencePath}/rooms", setup.Owner.Token));
        Assert.Equal(2, FindById(rooms, setup.RoomIds[0]).GetProperty("publishedSessionCount").GetInt32());
        Assert.Equal(1, FindById(rooms, setup.RoomIds[1]).GetProperty("publishedSessionCount").GetInt32());

        var conference = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, conferencePath, setup.Owner.Token));
        Assert.Equal(2, FindById(conference.GetProperty("days"), setup.DayIds[0]).GetProperty("publishedSessionCount").GetInt32());
        Assert.Equal(1, FindById(conference.GetProperty("days"), setup.DayIds[1]).GetProperty("publishedSessionCount").GetInt32());

        // Hội nghị Scheduled: duyệt vẫn được (Id lạ chỉ bị bỏ qua, không lỗi trạng thái).
        var approve = await ReadOkJsonAsync(await _api.SendAsync(
            HttpMethod.Post, $"{conferencePath}/registrations/approve", setup.Owner.Token, new { registrationIds = new[] { Guid.NewGuid() } }));
        Assert.Equal(0, approve.GetProperty("changedCount").GetInt32());
    }

    // ---------- HELPER: ĐƯỜNG DẪN, ĐỌC JSON ----------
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

    private static JsonElement FindVersion(JsonElement list, Guid versionId)
    {
        return FindById(list.GetProperty("items"), versionId);
    }

    private static JsonElement FindById(JsonElement array, Guid id)
    {
        foreach (var element in array.EnumerateArray())
        {
            if (element.GetProperty("id").GetGuid() == id)
            {
                return element;
            }
        }

        throw new InvalidOperationException("Element not found.");
    }

    private static async Task AssertFinishedAsync(HttpResponseMessage response)
    {
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "ConferenceFinished");
    }

    // ---------- HELPER: GỌI API ----------
    private async Task<HttpResponseMessage> RescheduleAsync(Setup setup, Guid versionId, Guid[] lockedSessionIds)
    {
        var path = $"{VersionsPath(setup.ConferenceId)}/{versionId}/reschedule";
        return await _api.SendAsync(HttpMethod.Post, path, setup.Owner.Token, new { lockedSessionIds });
    }

    private async Task<JsonElement> GetVersionAsync(Setup setup, Guid versionId)
    {
        return await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{VersionsPath(setup.ConferenceId)}/{versionId}", setup.Owner.Token));
    }

    private async Task PlaceAsync(Setup setup, Guid sessionId, Guid dayId, Guid roomId)
    {
        var path = $"{VersionsPath(setup.ConferenceId)}/{setup.VersionId}/items/{sessionId}/placement";
        await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Put, path, setup.Owner.Token, new { dayId, startTime = "09:00", roomId }));
    }

    // Chạy job như Hangfire: scope DI riêng, gửi đúng command của job.
    private async Task ExecuteAsync(Guid versionId)
    {
        await using var scope = _webFactory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ExecuteScheduleRunCommand(versionId));
    }

    // Như job BR81 khi đã qua ngày cuối.
    private async Task MarkFinishedAsync(Guid conferenceId)
    {
        await using var scope = _webFactory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        var conference = await dbContext.Set<Conference>()
            .Include(stored => stored.Days)
            .SingleAsync(stored => stored.Id == conferenceId);
        conference.RefreshStatus(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc), new DateOnly(2027, 1, 1));
        Assert.Equal(ConferenceStatus.Finished, conference.Status);
        await dbContext.SaveChangesAsync();
    }

    // ---------- HELPER: DỮ LIỆU ----------

    // Hội nghị 03–04/12, phòng P101 (100) + P102 (60), phiên A (diễn giả Long đã nhận lời), B, C; Lan đã duyệt,
    // quan tâm A. Chạy xếp lịch rồi đặt tay A 09:00 P101, B 09:00 P102 ngày 1, C 09:00 P101 ngày 2 → công bố Bản 1.
    private async Task<Setup> CreatePublishedAsync()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var roomIds = new List<Guid>();
        foreach (var (name, capacity) in new[] { ("P101", 100), ("P102", 60) })
        {
            var roomResponse = await _api.SendAsync(HttpMethod.Post, $"{ManagePath}/{conferenceId}/rooms", owner.Token, new { name, capacity });
            roomIds.Add(await ReadCreatedIdAsync(roomResponse));
        }

        var sessionA = await _api.CreateSessionAsync(owner.Token, conferenceId, new { titleVi = "A", titleEn = "A", durationMinutes = 60 });
        var sessionB = await _api.CreateSessionAsync(owner.Token, conferenceId, new { titleVi = "B", titleEn = "B", durationMinutes = 60 });
        var sessionC = await _api.CreateSessionAsync(owner.Token, conferenceId, new { titleVi = "C", titleEn = "C", durationMinutes = 60 });

        var speaker = await _api.CreateAccountAsync(RoleCodes.Attendee, "Long");
        await _api.InviteAsync(owner.Token, conferenceId, sessionA, speaker.Email);
        await _api.RespondAsync(speaker.Token, sessionA, "Accepted");

        var ticketTypeId = await _api.CreateTicketTypeAsync(owner.Token, conferenceId, "Vé thường", 0m, 10);
        await _api.OpenRegistrationAsync(owner.Token, conferenceId, "2026-12-01T23:59:00+07:00");
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee, "Lan");
        var registerBody = new { ticketTypeId, dietType = "Regular", allergies = Array.Empty<string>(), sessionIds = new[] { sessionA } };
        var registerResponse = await _api.SendAsync(HttpMethod.Post, $"/api/conferences/{conferenceId}/registrations", attendee.Token, registerBody);
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        await ApproveAllPendingAsync(owner.Token, conferenceId);
        await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, $"{ManagePath}/{conferenceId}/registration/close", owner.Token));

        var dayIds = await _api.GetDayIdsAsync(owner.Token, conferenceId);
        var run = await ReadJsonAsync(await _api.SendAsync(HttpMethod.Post, VersionsPath(conferenceId), owner.Token, new { }));
        var versionId = run.GetProperty("id").GetGuid();
        await ExecuteAsync(versionId);

        var setup = new Setup(owner, speaker, attendee, conferenceId, versionId, sessionA, sessionB, sessionC, dayIds, roomIds);
        await PlaceAsync(setup, sessionA, dayIds[0], roomIds[0]);
        await PlaceAsync(setup, sessionB, dayIds[0], roomIds[1]);
        await PlaceAsync(setup, sessionC, dayIds[1], roomIds[0]);
        await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, $"{VersionsPath(conferenceId)}/{versionId}/publish", owner.Token));
        return setup;
    }

    private async Task ApproveAllPendingAsync(string token, Guid conferenceId)
    {
        var path = $"{ManagePath}/{conferenceId}/registrations";
        var list = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, token));
        var registrationIds = new List<Guid>();
        foreach (var registration in list.GetProperty("items").EnumerateArray())
        {
            registrationIds.Add(registration.GetProperty("id").GetGuid());
        }

        await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, $"{path}/approve", token, new { registrationIds }));
    }

    private sealed record Setup(
        TestAccount Owner,
        TestAccount Speaker,
        TestAccount Attendee,
        Guid ConferenceId,
        Guid VersionId,
        Guid SessionA,
        Guid SessionB,
        Guid SessionC,
        List<Guid> DayIds,
        List<Guid> RoomIds);
}
