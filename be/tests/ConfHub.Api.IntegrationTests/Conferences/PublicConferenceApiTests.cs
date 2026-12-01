using System.Net;
using System.Text.Json;
using ConfHub.Api.IntegrationTests.Support;
using ConfHub.Application.Common.Time;
using ConfHub.Domain.Accounts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using static ConfHub.Api.IntegrationTests.Support.ConferenceApiDriver;

namespace ConfHub.Api.IntegrationTests.Conferences;

// T4.1: API công khai — danh sách (UC10), chi tiết, chương trình, chi tiết phiên (UC11); BR41, BR47–BR49.
// Mỗi test đặt một "tag" ngẫu nhiên vào tên hội nghị rồi tìm theo tag, để không lẫn dữ liệu của test khác.
[Collection(ApiCollectionDefinition.Name)]
public sealed class PublicConferenceApiTests : IDisposable
{
    private const string PublicPath = "/api/conferences";

    private readonly TestClock _clock;
    private readonly WebApplicationFactory<Program> _webFactory;
    private readonly HttpClient _client;
    private readonly ConferenceApiDriver _api;

    // Cố định giờ nghiệp vụ 05/11/2026; giữ đồng hồ để tua cho hội nghị thành "đã diễn ra".
    public PublicConferenceApiTests(ConfHubApiFactory factory)
    {
        _clock = new TestClock(new DateTimeOffset(2026, 11, 5, 3, 0, 0, TimeSpan.Zero));
        var venueClock = new VenueClock(_clock, TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"));
        _webFactory = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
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

    // ---------- DANH SÁCH (UC10, BR47) ----------

    // Khách không token xem được; hội nghị Nháp không hiện; tìm theo tên tiếng Anh và địa điểm, không phân biệt hoa thường;
    // số phiên và giá thấp nhất đúng.
    [Fact]
    public async Task AnonymousListShowsPublicConferencesOnly()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var tag = NewTag();
        var openId = await CreateConferenceAsync(owner.Token, $"Green {tag}", "Hà Nội", "2026-12-03", "2026-12-04", "2026-12-01T23:59:00+07:00");
        await _api.CreateTicketTypeAsync(owner.Token, openId, "Vé thường", 300_000m, 250);
        await _api.CreateTicketTypeAsync(owner.Token, openId, "Vé sinh viên", 100_000m, 50);
        await _api.CreateSessionAsync(owner.Token, openId, SessionBody("Phiên 1"));
        await _api.CreateSessionAsync(owner.Token, openId, SessionBody("Phiên 2"));
        await _api.OpenRegistrationAsync(owner.Token, openId, "2026-12-01T23:59:00+07:00");
        await CreateConferenceAsync(owner.Token, $"Draft {tag}", "Hà Nội", "2026-12-03", "2026-12-04", "2026-12-01T23:59:00+07:00");

        var byName = await ListAsync($"?q={tag.ToUpperInvariant()}");
        Assert.Equal(1, byName.GetProperty("total").GetInt32());
        var item = byName.GetProperty("items")[0];
        Assert.Equal(openId, item.GetProperty("id").GetGuid());
        Assert.Equal("RegistrationOpen", item.GetProperty("status").GetString());
        Assert.Equal(2, item.GetProperty("sessionCount").GetInt32());
        Assert.Equal(100_000m, item.GetProperty("minPrice").GetDecimal());
        Assert.Equal("2026-12-03", item.GetProperty("firstDate").GetString());
        Assert.Equal("2026-12-04", item.GetProperty("lastDate").GetString());

        var venueTag = NewTag();
        var venueId = await CreateOpenConferenceAsync(owner.Token, "Hội thảo khác", $"Hội trường {venueTag}");
        var byVenue = await ListAsync($"?q={venueTag}");
        Assert.Equal(venueId, byVenue.GetProperty("items")[0].GetProperty("id").GetGuid());
    }

    // Bộ lọc: mặc định sắp diễn ra; "open" bỏ hội nghị đã đóng; "past" chỉ hội nghị đã qua ngày cuối.
    [Fact]
    public async Task FiltersSplitUpcomingOpenAndPast()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var tag = NewTag();
        var soonId = await CreateConferenceAsync(owner.Token, $"Soon {tag}", "Huế", "2026-11-10", "2026-11-10", "2026-11-09T17:00:00+07:00");
        await _api.CreateTicketTypeAsync(owner.Token, soonId, "Vé", 0m, 10);
        await _api.CreateSessionAsync(owner.Token, soonId, SessionBody("Phiên"));
        await _api.OpenRegistrationAsync(owner.Token, soonId, "2026-11-09T17:00:00+07:00");
        var laterId = await CreateOpenConferenceAsync(owner.Token, $"Later {tag}", "Đà Nẵng");
        var closedId = await CreateOpenConferenceAsync(owner.Token, $"Closed {tag}", "Cần Thơ");
        var closeResponse = await _api.SendAsync(HttpMethod.Post, $"{ManagePath}/{closedId}/registration/close", owner.Token);
        await ReadOkJsonAsync(closeResponse);

        // Sắp theo ngày đầu: hội nghị 10/11 đứng đầu; hai hội nghị cùng ngày 03/12 thì thứ tự theo Id.
        var upcoming = Ids(await ListAsync($"?q={tag}"));
        Assert.Equal(soonId, upcoming[0]);
        Assert.Equal(new HashSet<Guid> { soonId, laterId, closedId }, upcoming.ToHashSet());
        var open = Ids(await ListAsync($"?q={tag}&filter=open"));
        Assert.Equal(soonId, open[0]);
        Assert.Equal(new HashSet<Guid> { soonId, laterId }, open.ToHashSet());

        // Tua tới 15/11: hội nghị 10/11 thành "đã diễn ra", không còn ở danh sách sắp diễn ra.
        _clock.Advance(TimeSpan.FromDays(10));
        var past = await ListAsync($"?q={tag}&filter=past");
        Assert.Equal([soonId], Ids(past));
        Assert.Equal("RegistrationClosed", past.GetProperty("items")[0].GetProperty("status").GetString());
        Assert.Equal(new HashSet<Guid> { laterId, closedId }, Ids(await ListAsync($"?q={tag}")).ToHashSet());
    }

    // 12 hội nghị mỗi trang: 13 hội nghị → trang 2 còn 1; tham số sai → 400.
    [Fact]
    public async Task ListIsPagedAndValidated()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var tag = NewTag();
        for (var i = 1; i <= 13; i++)
        {
            await CreateOpenConferenceAsync(owner.Token, $"Paged {tag} {i}", "Hà Nội");
        }

        var firstPage = await ListAsync($"?q={tag}");
        Assert.Equal(13, firstPage.GetProperty("total").GetInt32());
        Assert.Equal(12, firstPage.GetProperty("pageSize").GetInt32());
        Assert.Equal(12, firstPage.GetProperty("items").GetArrayLength());
        var secondPage = await ListAsync($"?q={tag}&page=2");
        Assert.Equal(2, secondPage.GetProperty("page").GetInt32());
        Assert.Equal(1, secondPage.GetProperty("items").GetArrayLength());

        await AssertValidationCodeAsync(await _api.SendAsync(HttpMethod.Get, $"{PublicPath}?page=0", null), "PageRange");
        await AssertValidationCodeAsync(await _api.SendAsync(HttpMethod.Get, $"{PublicPath}?filter=all", null), "InvalidFilter");
    }

    // ---------- CHI TIẾT, CHƯƠNG TRÌNH (UC11, BR41, BR48, BR49) ----------

    // Nháp → 404; công khai → ngày theo thứ tự, loại vé theo giá kèm số chỗ còn lại.
    [Fact]
    public async Task DetailShowsDaysAndTicketTypes()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var draftId = await _api.CreateConferenceAsync(owner.Token);
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, $"{PublicPath}/{draftId}", null), HttpStatusCode.NotFound, "NotFound");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, $"{PublicPath}/{draftId}/program", null), HttpStatusCode.NotFound, "NotFound");

        var conferenceId = await CreateOpenConferenceAsync(owner.Token, "Công nghệ Xanh 2026", "Hà Nội");
        await _api.CreateTicketTypeAsync(owner.Token, conferenceId, "Vé khách mời", 0m, 20);
        var detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{PublicPath}/{conferenceId}", null));

        Assert.Equal("RegistrationOpen", detail.GetProperty("status").GetString());
        Assert.True(detail.GetProperty("requireApproval").GetBoolean());
        var days = detail.GetProperty("days");
        Assert.Equal("2026-12-03", days[0].GetProperty("date").GetString());
        Assert.Equal("08:00", days[0].GetProperty("startTime").GetString());
        Assert.Equal("2026-12-04", days[1].GetProperty("date").GetString());
        var ticketTypes = detail.GetProperty("ticketTypes");
        Assert.Equal(2, ticketTypes.GetArrayLength());
        Assert.Equal(0m, ticketTypes[0].GetProperty("price").GetDecimal());
        Assert.Equal(20, ticketTypes[0].GetProperty("remaining").GetInt32());
        Assert.Equal(250, ticketTypes[1].GetProperty("remaining").GetInt32());
    }

    // Chương trình chỉ hiện diễn giả đã nhận lời, không lộ email; track có số màu theo thứ tự tạo;
    // chi tiết phiên có tóm tắt + track; phiên của hội nghị khác → 404.
    [Fact]
    public async Task ProgramShowsAcceptedSpeakersOnly()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var path = $"{ManagePath}/{conferenceId}/tracks";
        await ReadCreatedIdAsync(await _api.SendAsync(HttpMethod.Post, path, owner.Token, new { nameVi = "Kinh tế", nameEn = "Economy" }));
        var technologyId = await ReadCreatedIdAsync(await _api.SendAsync(HttpMethod.Post, path, owner.Token, new { nameVi = "Công nghệ", nameEn = "Technology" }));
        var sessionBody = new
        {
            titleVi = "AI trong nông nghiệp",
            titleEn = "AI in agriculture",
            abstractVi = "Tóm tắt",
            abstractEn = "Abstract",
            trackId = technologyId,
            durationMinutes = 60
        };
        var sessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, sessionBody);
        var plainSessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody("Phiên không track"));
        var accepted = await _api.CreateAccountAsync(RoleCodes.Attendee, "Trần Long");
        var pending = await _api.CreateAccountAsync(RoleCodes.Attendee, "Nguyễn Hoa");
        await _api.InviteAsync(owner.Token, conferenceId, sessionId, accepted.Email);
        await _api.InviteAsync(owner.Token, conferenceId, sessionId, pending.Email);
        await _api.RespondAsync(accepted.Token, sessionId, "Accepted");
        await _api.CreateTicketTypeAsync(owner.Token, conferenceId, "Vé thường", 300_000m, 250);
        await _api.OpenRegistrationAsync(owner.Token, conferenceId, "2026-12-01T23:59:00+07:00");

        var programResponse = await _api.SendAsync(HttpMethod.Get, $"{PublicPath}/{conferenceId}/program", null);
        var programText = await programResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain(accepted.Email, programText, StringComparison.Ordinal);
        Assert.DoesNotContain(pending.Email, programText, StringComparison.Ordinal);
        var program = await ReadOkJsonAsync(programResponse);

        var tracks = program.GetProperty("tracks");
        Assert.Equal("Economy", tracks[0].GetProperty("nameEn").GetString());
        Assert.Equal(1, tracks[1].GetProperty("colorIndex").GetInt32());
        var sessions = program.GetProperty("sessions");
        Assert.Equal(sessionId, sessions[0].GetProperty("id").GetGuid());
        Assert.Equal(technologyId, sessions[0].GetProperty("trackId").GetGuid());
        var speakers = sessions[0].GetProperty("speakers");
        Assert.Equal(1, speakers.GetArrayLength());
        Assert.Equal("Trần Long", speakers[0].GetProperty("fullName").GetString());
        Assert.Equal("Trường", speakers[0].GetProperty("organization").GetString());
        Assert.Equal(plainSessionId, sessions[1].GetProperty("id").GetGuid());
        Assert.Equal(JsonValueKind.Null, sessions[1].GetProperty("trackId").ValueKind);
        Assert.Equal(0, sessions[1].GetProperty("speakers").GetArrayLength());

        var session = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{PublicPath}/{conferenceId}/sessions/{sessionId}", null));
        Assert.Equal("Abstract", session.GetProperty("abstractEn").GetString());
        Assert.Equal(1, session.GetProperty("track").GetProperty("colorIndex").GetInt32());
        Assert.Equal(1, session.GetProperty("speakers").GetArrayLength());
        Assert.True(session.GetProperty("speakers")[0].TryGetProperty("bio", out _));

        var otherConferenceId = await CreateOpenConferenceAsync(owner.Token, "Hội nghị khác", "Hà Nội");
        var wrongPath = $"{PublicPath}/{otherConferenceId}/sessions/{sessionId}";
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, wrongPath, null), HttpStatusCode.NotFound, "NotFound");
    }

    // ---------- HELPER ----------
    private static string NewTag()
    {
        return Guid.NewGuid().ToString("N")[..10];
    }

    private static object SessionBody(string titleVi)
    {
        return new { titleVi, titleEn = "Session", durationMinutes = 60 };
    }

    private static List<Guid> Ids(JsonElement page)
    {
        var ids = new List<Guid>();
        foreach (var item in page.GetProperty("items").EnumerateArray())
        {
            ids.Add(item.GetProperty("id").GetGuid());
        }

        return ids;
    }

    private async Task<JsonElement> ListAsync(string queryString)
    {
        return await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, PublicPath + queryString, null));
    }

    private async Task<Guid> CreateConferenceAsync(
        string token,
        string nameEn,
        string venue,
        string startDate,
        string endDate,
        string registrationCloseAt)
    {
        var body = new
        {
            nameVi = nameEn,
            nameEn,
            venue,
            startDate,
            endDate,
            dayStartTime = "08:00",
            dayEndTime = "17:00",
            registrationCloseAt,
            requireApproval = true
        };
        return await ReadCreatedIdAsync(await _api.SendAsync(HttpMethod.Post, ManagePath, token, body));
    }

    // Hội nghị 03–04/12/2026 đã mở đăng ký (1 loại vé 300 000 đ / 250 vé, 1 phiên).
    private async Task<Guid> CreateOpenConferenceAsync(string token, string nameEn, string venue)
    {
        var conferenceId = await CreateConferenceAsync(token, nameEn, venue, "2026-12-03", "2026-12-04", "2026-12-01T23:59:00+07:00");
        await _api.CreateTicketTypeAsync(token, conferenceId, "Vé thường", 300_000m, 250);
        await _api.CreateSessionAsync(token, conferenceId, SessionBody("Phiên"));
        await _api.OpenRegistrationAsync(token, conferenceId, "2026-12-01T23:59:00+07:00");
        return conferenceId;
    }
}
