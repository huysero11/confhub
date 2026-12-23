using System.Net;
using System.Text.Json;
using ConfHub.Api.IntegrationTests.Support;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Schedules.ExecuteScheduleRun;
using ConfHub.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using static ConfHub.Api.IntegrationTests.Support.ConferenceApiDriver;

namespace ConfHub.Api.IntegrationTests.Schedules;

// T5.3: chương trình có giờ (BR77), lịch của tôi + trùng giờ (BR83, BR84), sửa phiên quan tâm sau công bố (BR76),
// lời mời có giờ (BR85), cache chương trình (test thay Redis bằng cache trong bộ nhớ).
[Collection(ApiCollectionDefinition.Name)]
public sealed class PublishedProgramApiTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _webFactory;
    private readonly HttpClient _client;
    private readonly ConferenceApiDriver _api;

    // Giờ nghiệp vụ 05/11/2026 như ScheduleEditApiTests.
    public PublishedProgramApiTests(ConfHubApiFactory factory)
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

    // ---------- CHƯƠNG TRÌNH CÔNG KHAI (BR77) ----------

    // Bản nháp chưa lộ ra ngoài; công bố xong mỗi phiên có ngày, giờ, phòng; ngày kèm khung nghỉ.
    [Fact]
    public async Task ProgramShowsPlacementsOnlyAfterPublish()
    {
        var setup = await CreatePlacedDraftAsync();

        var draftProgram = await GetProgramAsync(setup, null);
        Assert.False(draftProgram.GetProperty("isScheduled").GetBoolean());
        Assert.Equal(JsonValueKind.Null, FindSession(draftProgram, setup.SessionA).GetProperty("placement").ValueKind);
        var firstDay = draftProgram.GetProperty("days")[0];
        Assert.Equal("2026-12-03", firstDay.GetProperty("date").GetString());
        Assert.Equal("12:00", firstDay.GetProperty("breaks")[0].GetProperty("startTime").GetString());

        await PublishAsync(setup, setup.VersionId);

        var program = await GetProgramAsync(setup, null);
        Assert.True(program.GetProperty("isScheduled").GetBoolean());
        AssertPlacement(FindSession(program, setup.SessionA), setup.DayIds[0], "09:00", "10:00", "P101");
        AssertPlacement(FindSession(program, setup.SessionC), setup.DayIds[0], "09:30", "10:15", "P102");
        AssertPlacement(FindSession(program, setup.SessionB), setup.DayIds[1], "09:00", "10:30", "P101");
    }

    // Công bố lại thì chương trình (đã nằm trong cache) đổi theo bản mới ngay.
    [Fact]
    public async Task RepublishShowsNewPlacementImmediately()
    {
        var setup = await CreatePlacedDraftAsync();
        await PublishAsync(setup, setup.VersionId);
        AssertPlacement(FindSession(await GetProgramAsync(setup, null), setup.SessionA), setup.DayIds[0], "09:00", "10:00", "P101");

        var secondVersionId = await RunAndExecuteAsync(setup.Owner.Token, setup.ConferenceId);
        await PlaceAsync(setup, secondVersionId, setup.SessionA, setup.DayIds[1], "13:00", setup.RoomIds[1]);
        await PlaceAsync(setup, secondVersionId, setup.SessionB, setup.DayIds[1], "09:00", setup.RoomIds[0]);
        await PlaceAsync(setup, secondVersionId, setup.SessionC, setup.DayIds[0], "09:30", setup.RoomIds[1]);
        await PublishAsync(setup, secondVersionId);

        AssertPlacement(FindSession(await GetProgramAsync(setup, null), setup.SessionA), setup.DayIds[1], "13:00", "14:00", "P102");
    }

    // ---------- LỊCH CỦA TÔI (BR83, BR84) VÀ SỬA PHIÊN QUAN TÂM (BR76) ----------

    // Lan quan tâm A (09:00–10:00) và C (09:30–10:15) cùng ngày → 1 cặp trùng; bỏ sao C sau công bố → hết trùng.
    [Fact]
    public async Task AgendaCountsConflictsAndInterestsReopenAfterPublish()
    {
        var setup = await CreatePlacedDraftAsync();
        await PublishAsync(setup, setup.VersionId);

        var agenda = await GetAgendaAsync(setup, setup.Attendee.Token);

        Assert.True(agenda.GetProperty("isScheduled").GetBoolean());
        Assert.Equal("Approved", agenda.GetProperty("registrationStatus").GetString());
        Assert.True(agenda.GetProperty("canEditInterests").GetBoolean());
        Assert.Equal(1, agenda.GetProperty("conflictPairCount").GetInt32());
        var day = Assert.Single(agenda.GetProperty("days").EnumerateArray());
        Assert.Equal("2026-12-03", day.GetProperty("date").GetString());
        var items = day.GetProperty("items");
        Assert.Equal(setup.SessionA, items[0].GetProperty("sessionId").GetGuid());
        Assert.Equal("Long", items[0].GetProperty("speakerNames")[0].GetString());
        Assert.Equal(setup.SessionC, items[0].GetProperty("conflictsWith")[0].GetGuid());
        Assert.Equal("P102", items[1].GetProperty("roomName").GetString());
        Assert.Empty(agenda.GetProperty("unscheduled").EnumerateArray());
        var registration = await ReadOkJsonAsync(await _api.SendAsync(
            HttpMethod.Get, $"/api/me/registrations/{setup.ConferenceId}", setup.Attendee.Token));
        Assert.False(registration.GetProperty("canEdit").GetBoolean());
        Assert.True(registration.GetProperty("canEditInterests").GetBoolean());

        var update = await UpdateInterestsAsync(setup, setup.Attendee.Token, setup.SessionA);

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var updated = await GetAgendaAsync(setup, setup.Attendee.Token);
        Assert.Equal(0, updated.GetProperty("conflictPairCount").GetInt32());
        Assert.Single(updated.GetProperty("days")[0].GetProperty("items").EnumerateArray());
    }

    // Chưa công bố: phiên quan tâm không có giờ; từ lúc đóng đăng ký tới lúc công bố không sửa được (BR55).
    [Fact]
    public async Task AgendaBeforePublishListsInterestsWithoutTimes()
    {
        var setup = await CreatePlacedDraftAsync();

        var agenda = await GetAgendaAsync(setup, setup.Attendee.Token);

        Assert.False(agenda.GetProperty("isScheduled").GetBoolean());
        Assert.False(agenda.GetProperty("canEditInterests").GetBoolean());
        Assert.Empty(agenda.GetProperty("days").EnumerateArray());

        // Đồng hồ của test đứng yên nên các phiên cùng CreatedAt, thứ tự trả về không cố định → tra theo Id.
        var durations = new Dictionary<Guid, int>();
        foreach (var item in agenda.GetProperty("unscheduled").EnumerateArray())
        {
            durations.Add(item.GetProperty("sessionId").GetGuid(), item.GetProperty("durationMinutes").GetInt32());
        }

        Assert.Equal(2, durations.Count);
        Assert.Equal(60, durations[setup.SessionA]);
        Assert.Equal(45, durations[setup.SessionC]);
        await AssertProblemAsync(
            await UpdateInterestsAsync(setup, setup.Attendee.Token, setup.SessionA),
            HttpStatusCode.UnprocessableEntity,
            "RegistrationNotOpen");
    }

    // Không có đăng ký trong hội nghị (diễn giả Long chưa đăng ký tham dự) → 404.
    [Fact]
    public async Task AgendaWithoutRegistrationIsNotFound()
    {
        var setup = await CreatePlacedDraftAsync();

        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Get, AgendaPath(setup), setup.Speaker.Token), HttpStatusCode.NotFound, "NotFound");
    }

    // ---------- LỜI MỜI TRÌNH BÀY (BR85) ----------

    // Trước khi công bố lời mời không có giờ; công bố xong có ngày, giờ, phòng.
    [Fact]
    public async Task SpeakingShowsPlacementAfterPublish()
    {
        var setup = await CreatePlacedDraftAsync();
        var before = FindConference(await GetSpeakingAsync(setup), setup.ConferenceId);
        Assert.False(before.GetProperty("isScheduled").GetBoolean());
        Assert.Equal(JsonValueKind.Null, before.GetProperty("sessions")[0].GetProperty("placement").ValueKind);

        await PublishAsync(setup, setup.VersionId);

        var after = FindConference(await GetSpeakingAsync(setup), setup.ConferenceId);
        Assert.True(after.GetProperty("isScheduled").GetBoolean());
        var placement = after.GetProperty("sessions")[0].GetProperty("placement");
        Assert.Equal("2026-12-03", placement.GetProperty("date").GetString());
        Assert.Equal("09:00", placement.GetProperty("startTime").GetString());
        Assert.Equal("10:00", placement.GetProperty("endTime").GetString());
        Assert.Equal("P101", placement.GetProperty("roomName").GetString());
    }

    // ---------- HELPER: ĐỌC JSON ----------
    private static JsonElement FindSession(JsonElement program, Guid sessionId)
    {
        foreach (var session in program.GetProperty("sessions").EnumerateArray())
        {
            if (session.GetProperty("id").GetGuid() == sessionId)
            {
                return session;
            }
        }

        throw new InvalidOperationException("Session not found in program.");
    }

    private static JsonElement FindConference(JsonElement speaking, Guid conferenceId)
    {
        foreach (var conference in speaking.EnumerateArray())
        {
            if (conference.GetProperty("conferenceId").GetGuid() == conferenceId)
            {
                return conference;
            }
        }

        throw new InvalidOperationException("Conference not found in invitations.");
    }

    private static void AssertPlacement(JsonElement session, Guid dayId, string startTime, string endTime, string roomName)
    {
        var placement = session.GetProperty("placement");
        Assert.Equal(dayId, placement.GetProperty("dayId").GetGuid());
        Assert.Equal(startTime, placement.GetProperty("startTime").GetString());
        Assert.Equal(endTime, placement.GetProperty("endTime").GetString());
        Assert.Equal(roomName, placement.GetProperty("roomName").GetString());
    }

    private static string AgendaPath(Setup setup)
    {
        return $"/api/me/registrations/{setup.ConferenceId}/agenda";
    }

    private static string VersionsPath(Guid conferenceId)
    {
        return $"{ManagePath}/{conferenceId}/schedule-versions";
    }

    // ---------- HELPER: GỌI API ----------
    private async Task<JsonElement> GetProgramAsync(Setup setup, string? token)
    {
        return await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"/api/conferences/{setup.ConferenceId}/program", token));
    }

    private async Task<JsonElement> GetAgendaAsync(Setup setup, string token)
    {
        return await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, AgendaPath(setup), token));
    }

    private async Task<JsonElement> GetSpeakingAsync(Setup setup)
    {
        return await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, "/api/me/speaking", setup.Speaker.Token));
    }

    private async Task<HttpResponseMessage> UpdateInterestsAsync(Setup setup, string token, params Guid[] sessionIds)
    {
        var path = $"/api/me/registrations/{setup.ConferenceId}/interests";
        return await _api.SendAsync(HttpMethod.Put, path, token, new { sessionIds });
    }

    private async Task PublishAsync(Setup setup, Guid versionId)
    {
        var path = $"{VersionsPath(setup.ConferenceId)}/{versionId}/publish";
        await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, path, setup.Owner.Token));
    }

    private async Task PlaceAsync(Setup setup, Guid versionId, Guid sessionId, Guid dayId, string startTime, Guid roomId)
    {
        var path = $"{VersionsPath(setup.ConferenceId)}/{versionId}/items/{sessionId}/placement";
        await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Put, path, setup.Owner.Token, new { dayId, startTime, roomId }));
    }

    // Chạy job như Hangfire: scope DI riêng, gửi đúng command của job.
    private async Task<Guid> RunAndExecuteAsync(string token, Guid conferenceId)
    {
        var run = await ReadJsonAsync(await _api.SendAsync(HttpMethod.Post, VersionsPath(conferenceId), token, new { }));
        var versionId = run.GetProperty("id").GetGuid();
        await using var scope = _webFactory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ExecuteScheduleRunCommand(versionId));
        return versionId;
    }

    // ---------- HELPER: DỮ LIỆU ----------

    // Hội nghị 03–04/12 (nghỉ trưa 12:00–13:00 ngày đầu), phòng P101, P102; phiên A 60 phút (diễn giả Long đã nhận
    // lời), B 90 phút, C 45 phút. Lan quan tâm A + C, Mai quan tâm C, cả hai đã duyệt; đóng đăng ký, chạy xếp lịch rồi
    // đặt tay: A ngày 1 09:00 P101, C ngày 1 09:30 P102 (trùng giờ A), B ngày 2 09:00 P101 → bản nháp công bố được.
    private async Task<Setup> CreatePlacedDraftAsync()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var dayIds = await _api.GetDayIdsAsync(owner.Token, conferenceId);
        var breakBody = new { name = "Nghỉ trưa", startTime = "12:00", endTime = "13:00" };
        await ReadCreatedIdAsync(await _api.SendAsync(
            HttpMethod.Post, $"{ManagePath}/{conferenceId}/days/{dayIds[0]}/breaks", owner.Token, breakBody));
        var roomIds = new List<Guid>();
        foreach (var (name, capacity) in new[] { ("P101", 100), ("P102", 60) })
        {
            var roomResponse = await _api.SendAsync(HttpMethod.Post, $"{ManagePath}/{conferenceId}/rooms", owner.Token, new { name, capacity });
            roomIds.Add(await ReadCreatedIdAsync(roomResponse));
        }

        var sessionA = await _api.CreateSessionAsync(owner.Token, conferenceId, new { titleVi = "A", titleEn = "A", durationMinutes = 60 });
        var sessionB = await _api.CreateSessionAsync(owner.Token, conferenceId, new { titleVi = "B", titleEn = "B", durationMinutes = 90 });
        var sessionC = await _api.CreateSessionAsync(owner.Token, conferenceId, new { titleVi = "C", titleEn = "C", durationMinutes = 45 });

        var speaker = await _api.CreateAccountAsync(RoleCodes.Attendee, "Long");
        await _api.InviteAsync(owner.Token, conferenceId, sessionA, speaker.Email);
        await _api.RespondAsync(speaker.Token, sessionA, "Accepted");

        var ticketTypeId = await _api.CreateTicketTypeAsync(owner.Token, conferenceId, "Vé thường", 0m, 10);
        await _api.OpenRegistrationAsync(owner.Token, conferenceId, "2026-12-01T23:59:00+07:00");
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee, "Lan");
        var otherAttendee = await _api.CreateAccountAsync(RoleCodes.Attendee, "Mai");
        await RegisterAsync(attendee.Token, conferenceId, ticketTypeId, sessionA, sessionC);
        await RegisterAsync(otherAttendee.Token, conferenceId, ticketTypeId, sessionC);
        await ApproveAllPendingAsync(owner.Token, conferenceId);
        await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, $"{ManagePath}/{conferenceId}/registration/close", owner.Token));

        var versionId = await RunAndExecuteAsync(owner.Token, conferenceId);
        var setup = new Setup(owner, speaker, attendee, conferenceId, versionId, sessionA, sessionB, sessionC, dayIds, roomIds);
        await PlaceAsync(setup, versionId, sessionA, dayIds[0], "09:00", roomIds[0]);
        await PlaceAsync(setup, versionId, sessionC, dayIds[0], "09:30", roomIds[1]);
        await PlaceAsync(setup, versionId, sessionB, dayIds[1], "09:00", roomIds[0]);
        return setup;
    }

    private async Task RegisterAsync(string token, Guid conferenceId, Guid ticketTypeId, params Guid[] sessionIds)
    {
        var body = new { ticketTypeId, dietType = "Regular", allergies = Array.Empty<string>(), sessionIds };
        var response = await _api.SendAsync(HttpMethod.Post, $"/api/conferences/{conferenceId}/registrations", token, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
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
