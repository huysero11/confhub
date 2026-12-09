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

// T5.5: chỉnh tay bản nháp (UC16 — BR70–BR72), công bố (UC17 — BR73, BR74), email lịch (BR75).
[Collection(ApiCollectionDefinition.Name)]
public sealed class ScheduleEditApiTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _webFactory;
    private readonly HttpClient _client;
    private readonly ConferenceApiDriver _api;
    private readonly FakeEmailSender _emails;

    // Giờ nghiệp vụ 05/11/2026 như ScheduleApiTests: mở đăng ký, duyệt, đóng ngay rồi chạy xếp lịch.
    public ScheduleEditApiTests(ConfHubApiFactory factory)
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
        _emails = factory.EmailSender;
    }

    public void Dispose()
    {
        _client.Dispose();
        _webFactory.Dispose();
    }

    // ---------- VỊ TRÍ GỢI Ý (BR71) ----------

    // Ô trống hợp lệ có codes rỗng; ô đang có phiên B → trùng phòng (H3); phiên lạ → 404.
    [Fact]
    public async Task OptionsMarkCellsWithViolationCodes()
    {
        var setup = await CreateDraftAsync();
        var placementB = FindItem(await GetVersionAsync(setup, setup.VersionId), setup.SessionB).GetProperty("placement");

        var options = await ReadOkJsonAsync(await _api.SendAsync(
            HttpMethod.Get, $"{ItemPath(setup, setup.VersionId, setup.SessionA)}/options", setup.Owner.Token));
        var cells = options.GetProperty("cells");

        Assert.Contains(cells.EnumerateArray(), cell => cell.GetProperty("codes").GetArrayLength() == 0);
        var cellOfB = FindCell(cells, placementB);
        Assert.Contains(cellOfB.GetProperty("codes").EnumerateArray(), code => code.GetString() == "H3");

        var unknownPath = $"{ItemPath(setup, setup.VersionId, Guid.NewGuid())}/options";
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, unknownPath, setup.Owner.Token), HttpStatusCode.NotFound, "NotFound");
    }

    // ---------- ĐẶT, BỎ XẾP, GHIM (BR70, BR72) ----------

    // Đặt vào ô vi phạm vẫn lưu (tô đỏ) và chặn công bố; đặt lại vào ô hợp lệ thì hết vi phạm.
    [Fact]
    public async Task PlacementOnViolationIsSavedAndBlocksPublish()
    {
        var setup = await CreateDraftAsync();
        var placementB = FindItem(await GetVersionAsync(setup, setup.VersionId), setup.SessionB).GetProperty("placement");

        var clash = await ReadOkJsonAsync(await PlaceAsync(setup, setup.VersionId, setup.SessionA, placementB));

        var placementA = FindItem(clash, setup.SessionA).GetProperty("placement");
        Assert.Equal(placementB.GetProperty("startTime").GetString(), placementA.GetProperty("startTime").GetString());
        Assert.Contains(clash.GetProperty("violations").EnumerateArray(), violation => violation.GetProperty("code").GetString() == "H3");
        Assert.True(clash.GetProperty("publishCheck").GetProperty("violationCount").GetInt32() > 0);
        await AssertProblemAsync(await PublishAsync(setup, setup.VersionId), HttpStatusCode.UnprocessableEntity, "ScheduleHasViolations");

        var validCell = await FindValidCellAsync(setup, setup.VersionId, setup.SessionA);
        var fixedDetail = await ReadOkJsonAsync(await PlaceAsync(setup, setup.VersionId, setup.SessionA, validCell));
        Assert.Empty(fixedDetail.GetProperty("violations").EnumerateArray());
        Assert.Equal(0, fixedDetail.GetProperty("publishCheck").GetProperty("violationCount").GetInt32());
    }

    // Vị trí không vẽ được trên lưới → 400 theo trường; phiên lạ → 404.
    [Fact]
    public async Task PlacementOffTheGridIsRejected()
    {
        var setup = await CreateDraftAsync();
        var dayId = setup.DayIds[0];
        var roomId = setup.RoomIds[0];

        await AssertValidationCodeAsync(await PlaceAsync(setup, setup.SessionA, Guid.NewGuid(), "09:00", roomId), "DayNotInConference");
        await AssertValidationCodeAsync(await PlaceAsync(setup, setup.SessionA, dayId, "09:00", Guid.NewGuid()), "RoomNotInConference");
        await AssertValidationCodeAsync(await PlaceAsync(setup, setup.SessionA, dayId, "09:10", roomId), "PlacementOutsideDay");
        await AssertValidationCodeAsync(await PlaceAsync(setup, setup.SessionA, dayId, "16:30", roomId), "PlacementOutsideDay");
        await AssertProblemAsync(await PlaceAsync(setup, Guid.NewGuid(), dayId, "09:00", roomId), HttpStatusCode.NotFound, "NotFound");
    }

    // Ghim → bỏ xếp làm mất ghim; ghim phiên chưa xếp → 422; còn phiên chưa xếp thì không công bố được.
    [Fact]
    public async Task UnplaceClearsLockAndBlocksPublish()
    {
        var setup = await CreateDraftAsync();
        AssertNoContent(await LockAsync(setup, setup.VersionId, setup.SessionA, true));
        Assert.True(FindItem(await GetVersionAsync(setup, setup.VersionId), setup.SessionA).GetProperty("isLocked").GetBoolean());

        var unplaced = await ReadOkJsonAsync(await _api.SendAsync(
            HttpMethod.Delete, $"{ItemPath(setup, setup.VersionId, setup.SessionA)}/placement", setup.Owner.Token));

        var itemA = FindItem(unplaced, setup.SessionA);
        Assert.Equal(JsonValueKind.Null, itemA.GetProperty("placement").ValueKind);
        Assert.False(itemA.GetProperty("isLocked").GetBoolean());
        Assert.Equal(JsonValueKind.Null, itemA.GetProperty("unplacedReason").ValueKind);
        Assert.Equal(1, unplaced.GetProperty("publishCheck").GetProperty("unplacedCount").GetInt32());
        await AssertProblemAsync(
            await LockAsync(setup, setup.VersionId, setup.SessionA, true), HttpStatusCode.UnprocessableEntity, "SessionNotPlaced");
        await AssertProblemAsync(await PublishAsync(setup, setup.VersionId), HttpStatusCode.UnprocessableEntity, "UnplacedSessions");
    }

    // ---------- CÔNG BỐ, EMAIL (BR73–BR75) ----------

    // Lần đầu: hội nghị → Scheduled, bản chỉ xem; email mọi người đã duyệt + diễn giả (diễn giả kèm phiên của mình).
    [Fact]
    public async Task FirstPublishSchedulesConferenceAndEmailsEveryone()
    {
        var setup = await CreateDraftAsync();
        var check = (await GetVersionAsync(setup, setup.VersionId)).GetProperty("publishCheck");
        Assert.True(check.GetProperty("isFirstPublish").GetBoolean());
        Assert.Equal(3, check.GetProperty("recipientCount").GetInt32());

        var result = await ReadOkJsonAsync(await PublishAsync(setup, setup.VersionId));

        Assert.Equal("Scheduled", result.GetProperty("conferenceStatus").GetString());
        Assert.Equal(3, result.GetProperty("recipientCount").GetInt32());
        Assert.Equal(0, result.GetProperty("changedSessionCount").GetInt32());
        var published = await GetVersionAsync(setup, setup.VersionId);
        Assert.Equal("Published", published.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, published.GetProperty("publishCheck").ValueKind);
        Assert.Equal(ConferenceStatus.Scheduled, await GetStoredStatusAsync(setup.ConferenceId));
        await AssertProblemAsync(
            await LockAsync(setup, setup.VersionId, setup.SessionA, false), HttpStatusCode.UnprocessableEntity, "ScheduleNotEditable");

        Assert.Equal("First:", Assert.Single(await _emails.WaitForAsync(setup.Attendee.Email, FakeEmailSender.ScheduleKind)).Token);
        Assert.Equal("First:", Assert.Single(await _emails.WaitForAsync(setup.OtherAttendee.Email, FakeEmailSender.ScheduleKind)).Token);
        Assert.Equal("First:A", Assert.Single(await _emails.WaitForAsync(setup.Speaker.Email, FakeEmailSender.ScheduleKind)).Token);
    }

    // Công bố lại sau khi chỉ dời phiên A: bản cũ → Superseded; email chỉ tới diễn giả của A và người quan tâm A.
    [Fact]
    public async Task RepublishEmailsOnlyPeopleOfMovedSession()
    {
        var setup = await CreateDraftAsync();
        var firstDetail = await GetVersionAsync(setup, setup.VersionId);
        await ReadOkJsonAsync(await PublishAsync(setup, setup.VersionId));
        await _emails.WaitForAsync(setup.OtherAttendee.Email, FakeEmailSender.ScheduleKind);

        // Bản mới: B, C giữ đúng vị trí đã công bố; A dời sang một ô hợp lệ khác.
        var secondVersionId = await RunAndExecuteAsync(setup.Owner.Token, setup.ConferenceId);
        foreach (var sessionId in new[] { setup.SessionB, setup.SessionC })
        {
            var publishedPlacement = FindItem(firstDetail, sessionId).GetProperty("placement");
            await ReadOkJsonAsync(await PlaceAsync(setup, secondVersionId, sessionId, publishedPlacement));
        }

        var publishedPlacementA = FindItem(firstDetail, setup.SessionA).GetProperty("placement");
        var newCellA = await FindValidCellAsync(setup, secondVersionId, setup.SessionA, publishedPlacementA);
        var draft = await ReadOkJsonAsync(await PlaceAsync(setup, secondVersionId, setup.SessionA, newCellA));
        var check = draft.GetProperty("publishCheck");
        Assert.False(check.GetProperty("isFirstPublish").GetBoolean());
        Assert.Equal(1, check.GetProperty("changedSessionCount").GetInt32());
        Assert.Equal(2, check.GetProperty("recipientCount").GetInt32());

        var result = await ReadOkJsonAsync(await PublishAsync(setup, secondVersionId));

        Assert.Equal(1, result.GetProperty("changedSessionCount").GetInt32());
        var list = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, VersionsPath(setup.ConferenceId), setup.Owner.Token));
        Assert.Equal(secondVersionId, list.GetProperty("publishedVersionId").GetGuid());
        Assert.Equal("Superseded", FindVersion(list, setup.VersionId).GetProperty("status").GetString());

        var speakerEmails = await _emails.WaitForAsync(setup.Speaker.Email, FakeEmailSender.ScheduleKind, 2);
        Assert.Contains(speakerEmails, email => email.Token == "Changed:A");
        var attendeeEmails = await _emails.WaitForAsync(setup.Attendee.Email, FakeEmailSender.ScheduleKind, 2);
        Assert.Contains(attendeeEmails, email => email.Token == "Changed:A");
        Assert.Single(_emails.SentTo(setup.OtherAttendee.Email, FakeEmailSender.ScheduleKind));
    }

    // ---------- HELPER: ĐƯỜNG DẪN ----------
    private static string VersionsPath(Guid conferenceId)
    {
        return $"{ManagePath}/{conferenceId}/schedule-versions";
    }

    private static string ItemPath(Setup setup, Guid versionId, Guid sessionId)
    {
        return $"{VersionsPath(setup.ConferenceId)}/{versionId}/items/{sessionId}";
    }

    // ---------- HELPER: ĐỌC JSON ----------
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
        foreach (var version in list.GetProperty("items").EnumerateArray())
        {
            if (version.GetProperty("id").GetGuid() == versionId)
            {
                return version;
            }
        }

        throw new InvalidOperationException("Version not found in list.");
    }

    private static JsonElement FindCell(JsonElement cells, JsonElement placement)
    {
        foreach (var cell in cells.EnumerateArray())
        {
            if (IsSameCell(cell, placement))
            {
                return cell;
            }
        }

        throw new InvalidOperationException("Cell not found.");
    }

    private static bool IsSameCell(JsonElement cell, JsonElement placement)
    {
        return cell.GetProperty("dayId").GetGuid() == placement.GetProperty("dayId").GetGuid()
            && cell.GetProperty("startTime").GetString() == placement.GetProperty("startTime").GetString()
            && cell.GetProperty("roomId").GetGuid() == placement.GetProperty("roomId").GetGuid();
    }

    // ---------- HELPER: GỌI API ----------
    private async Task<HttpResponseMessage> PlaceAsync(Setup setup, Guid versionId, Guid sessionId, JsonElement placement)
    {
        var body = new
        {
            dayId = placement.GetProperty("dayId").GetGuid(),
            startTime = placement.GetProperty("startTime").GetString(),
            roomId = placement.GetProperty("roomId").GetGuid(),
        };
        return await _api.SendAsync(HttpMethod.Put, $"{ItemPath(setup, versionId, sessionId)}/placement", setup.Owner.Token, body);
    }

    private async Task<HttpResponseMessage> PlaceAsync(Setup setup, Guid sessionId, Guid dayId, string startTime, Guid roomId)
    {
        var body = new { dayId, startTime, roomId };
        return await _api.SendAsync(HttpMethod.Put, $"{ItemPath(setup, setup.VersionId, sessionId)}/placement", setup.Owner.Token, body);
    }

    private async Task<HttpResponseMessage> LockAsync(Setup setup, Guid versionId, Guid sessionId, bool isLocked)
    {
        return await _api.SendAsync(HttpMethod.Put, $"{ItemPath(setup, versionId, sessionId)}/lock", setup.Owner.Token, new { isLocked });
    }

    private async Task<HttpResponseMessage> PublishAsync(Setup setup, Guid versionId)
    {
        return await _api.SendAsync(HttpMethod.Post, $"{VersionsPath(setup.ConferenceId)}/{versionId}/publish", setup.Owner.Token);
    }

    private async Task<JsonElement> GetVersionAsync(Setup setup, Guid versionId)
    {
        return await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{VersionsPath(setup.ConferenceId)}/{versionId}", setup.Owner.Token));
    }

    // Ô hợp lệ đầu tiên (codes rỗng), khác vị trí excluded nếu có.
    private async Task<JsonElement> FindValidCellAsync(Setup setup, Guid versionId, Guid sessionId, JsonElement? excluded = null)
    {
        var options = await ReadOkJsonAsync(await _api.SendAsync(
            HttpMethod.Get, $"{ItemPath(setup, versionId, sessionId)}/options", setup.Owner.Token));
        foreach (var cell in options.GetProperty("cells").EnumerateArray())
        {
            if (cell.GetProperty("codes").GetArrayLength() == 0 && (excluded is null || !IsSameCell(cell, excluded.Value)))
            {
                return cell;
            }
        }

        throw new InvalidOperationException("No valid cell found.");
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

    private async Task<ConferenceStatus> GetStoredStatusAsync(Guid conferenceId)
    {
        await using var scope = _webFactory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        var conference = await dbContext.Set<Conference>().AsNoTracking().SingleAsync(stored => stored.Id == conferenceId);
        return conference.Status;
    }

    // ---------- HELPER: DỮ LIỆU ----------

    // Hội nghị 03–04/12, 2 phòng, 3 phiên (A có diễn giả Long đã nhận lời); Lan quan tâm A, Mai quan tâm C, cả hai
    // đã duyệt; đóng đăng ký rồi chạy xếp lịch → bản nháp đủ điều kiện công bố.
    private async Task<Setup> CreateDraftAsync()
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
        var sessionB = await _api.CreateSessionAsync(owner.Token, conferenceId, new { titleVi = "B", titleEn = "B", durationMinutes = 90 });
        var sessionC = await _api.CreateSessionAsync(owner.Token, conferenceId, new { titleVi = "C", titleEn = "C", durationMinutes = 45 });

        var speaker = await _api.CreateAccountAsync(RoleCodes.Attendee, "Long");
        await _api.InviteAsync(owner.Token, conferenceId, sessionA, speaker.Email);
        await _api.RespondAsync(speaker.Token, sessionA, "Accepted");

        var ticketTypeId = await _api.CreateTicketTypeAsync(owner.Token, conferenceId, "Vé thường", 0m, 10);
        await _api.OpenRegistrationAsync(owner.Token, conferenceId, "2026-12-01T23:59:00+07:00");
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee, "Lan");
        var otherAttendee = await _api.CreateAccountAsync(RoleCodes.Attendee, "Mai");
        await RegisterAsync(attendee.Token, conferenceId, ticketTypeId, sessionA);
        await RegisterAsync(otherAttendee.Token, conferenceId, ticketTypeId, sessionC);
        await ApproveAllPendingAsync(owner.Token, conferenceId);
        await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, $"{ManagePath}/{conferenceId}/registration/close", owner.Token));

        var dayIds = await _api.GetDayIdsAsync(owner.Token, conferenceId);
        var versionId = await RunAndExecuteAsync(owner.Token, conferenceId);

        return new Setup(owner, speaker, attendee, otherAttendee, conferenceId, versionId, sessionA, sessionB, sessionC, dayIds, roomIds);
    }

    private async Task RegisterAsync(string token, Guid conferenceId, Guid ticketTypeId, Guid sessionId)
    {
        var body = new { ticketTypeId, dietType = "Regular", allergies = Array.Empty<string>(), sessionIds = new[] { sessionId } };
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
        TestAccount OtherAttendee,
        Guid ConferenceId,
        Guid VersionId,
        Guid SessionA,
        Guid SessionB,
        Guid SessionC,
        List<Guid> DayIds,
        List<Guid> RoomIds);
}
