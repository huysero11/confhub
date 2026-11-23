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

[Collection(ApiCollectionDefinition.Name)]
public sealed class SpeakingApiTests : IDisposable
{
    private const string MePath = "/api/me/speaking";

    private readonly WebApplicationFactory<Program> _webFactory;
    private readonly HttpClient _client;
    private readonly ConferenceApiDriver _api;

    // Cố định giờ nghiệp vụ G3 như ConferenceApiTests; đồng hồ JWT giữ nguyên.
    public SpeakingApiTests(ConfHubApiFactory factory)
    {
        var clock = new TestClock(new DateTimeOffset(2026, 11, 5, 3, 0, 0, TimeSpan.Zero));
        var venueClock = new VenueClock(clock, TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"));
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

    // ---------- LỜI MỜI CỦA TÔI ----------

    // Chỉ cần đăng nhập, vai trò nào cũng được; chưa được mời → danh sách rỗng.
    [Fact]
    public async Task AnyLoggedInUserCanReadOwnInvitations()
    {
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, MePath, null), HttpStatusCode.Unauthorized, "Unauthorized");
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);

        var invitations = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, MePath, attendee.Token));

        Assert.Equal(0, invitations.GetArrayLength());
    }

    // Lời mời gom theo hội nghị, có track (màu theo thứ tự tạo) và đồng diễn giả.
    [Fact]
    public async Task InvitationsAreGroupedByConference()
    {
        var setup = await CreateInvitedSpeakerAsync();
        var trackPath = $"{ManagePath}/{setup.ConferenceId}/tracks";
        await ReadCreatedIdAsync(await _api.SendAsync(HttpMethod.Post, trackPath, setup.Owner.Token, new { nameVi = "Kinh tế", nameEn = "Economics" }));
        var secondTrackId = await ReadCreatedIdAsync(await _api.SendAsync(HttpMethod.Post, trackPath, setup.Owner.Token, new { nameVi = "Công nghệ", nameEn = "Technology" }));
        var secondSessionId = await _api.CreateSessionAsync(setup.Owner.Token, setup.ConferenceId, SessionBody("Second session", 60, secondTrackId));
        await _api.InviteAsync(setup.Owner.Token, setup.ConferenceId, secondSessionId, setup.Speaker.Email);
        var coSpeaker = await _api.CreateAccountAsync(RoleCodes.Attendee, "Minh");
        await _api.InviteAsync(setup.Owner.Token, setup.ConferenceId, secondSessionId, coSpeaker.Email);

        var invitations = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, MePath, setup.Speaker.Token));

        Assert.Equal(1, invitations.GetArrayLength());
        var conference = invitations[0];
        Assert.Equal(setup.ConferenceId, conference.GetProperty("conferenceId").GetGuid());
        Assert.Equal("2026-12-03", conference.GetProperty("firstDate").GetString());
        Assert.True(conference.GetProperty("canDeclareAvailability").GetBoolean());
        Assert.False(conference.GetProperty("availabilityDeclared").GetBoolean());
        Assert.Equal(2, conference.GetProperty("sessions").GetArrayLength());
        var secondSession = FindSession(conference, secondSessionId);
        Assert.Equal(1, secondSession.GetProperty("track").GetProperty("colorIndex").GetInt32());
        Assert.Equal("Pending", secondSession.GetProperty("myStatus").GetString());
        var coSpeakerJson = secondSession.GetProperty("coSpeakers")[0];
        Assert.Equal("Minh", coSpeakerJson.GetProperty("fullName").GetString());
        Assert.Equal(JsonValueKind.Null, FindSession(conference, setup.SessionId).GetProperty("track").ValueKind);
    }

    // BR34: nhận lời, rút lui; đã từ chối thì không tự nhận lại; phiên không mời mình → 404.
    [Fact]
    public async Task RespondFollowsTransitionsAndOwnership()
    {
        var setup = await CreateInvitedSpeakerAsync();
        var path = $"{MePath}/sessions/{setup.SessionId}";
        var stranger = await _api.CreateAccountAsync(RoleCodes.Attendee);

        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Put, path, stranger.Token, new { response = "Accepted" }), HttpStatusCode.NotFound, "NotFound");
        await AssertValidationCodeAsync(await _api.SendAsync(HttpMethod.Put, path, setup.Speaker.Token, new { response = "Pending" }), "InvalidResponse");

        var accepted = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Put, path, setup.Speaker.Token, new { response = "Accepted" }));
        Assert.Equal("Accepted", accepted.GetProperty("invitationStatus").GetString());
        Assert.False(accepted.GetProperty("availabilityDeclared").GetBoolean());

        var withdrawn = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Put, path, setup.Speaker.Token, new { response = "Declined" }));
        Assert.Equal("Declined", withdrawn.GetProperty("invitationStatus").GetString());
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Put, path, setup.Speaker.Token, new { response = "Accepted" }), HttpStatusCode.UnprocessableEntity, "InvalidInvitationStatus");
    }

    // ---------- GIỜ RẢNH CỦA DIỄN GIẢ ----------

    // BR36: chưa được mời / chỉ còn lời mời đã từ chối → 404.
    [Fact]
    public async Task OnlyActiveInvitationsCanDeclareAvailability()
    {
        var setup = await CreateInvitedSpeakerAsync();
        var path = $"{MePath}/conferences/{setup.ConferenceId}/availability";
        var stranger = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path, stranger.Token), HttpStatusCode.NotFound, "NotFound");

        var availability = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, setup.Speaker.Token));
        Assert.False(availability.GetProperty("declared").GetBoolean());
        Assert.Equal(["AllDay", "AllDay"], ReadModes(availability));

        await _api.RespondAsync(setup.Speaker.Token, setup.SessionId, "Declined");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path, setup.Speaker.Token), HttpStatusCode.NotFound, "NotFound");
    }

    // BR37, BR39, BR40: lưu cả bộ, đọc lại đúng chế độ; mọi ngày cả ngày → trở về chưa khai; cảnh báo khoảng ngắn.
    [Fact]
    public async Task SavingAvailabilityReplacesTheWholeSet()
    {
        var setup = await CreateInvitedSpeakerAsync();
        await _api.RespondAsync(setup.Speaker.Token, setup.SessionId, "Accepted");
        var path = $"{MePath}/conferences/{setup.ConferenceId}/availability";

        var rangesBody = AvailabilityBody(Day(setup.DayIds[0], "Ranges", Range("09:00", "10:00")), Day(setup.DayIds[1], "Unavailable"));
        var saved = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Put, path, setup.Speaker.Token, rangesBody));
        Assert.True(saved.GetProperty("declared").GetBoolean());
        Assert.Equal(["Ranges", "Unavailable"], ReadModes(saved));
        Assert.Equal(["NoRangeLongEnough"], ReadStrings(saved.GetProperty("warnings")));

        var reloaded = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, setup.Speaker.Token));
        var firstDay = reloaded.GetProperty("days")[0];
        Assert.Equal("09:00", firstDay.GetProperty("ranges")[0].GetProperty("startTime").GetString());
        Assert.Equal("17:00", firstDay.GetProperty("dayEndTime").GetString());

        var invitations = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, MePath, setup.Speaker.Token));
        Assert.True(invitations[0].GetProperty("availabilityDeclared").GetBoolean());

        var allDayBody = AvailabilityBody(Day(setup.DayIds[0], "AllDay"), Day(setup.DayIds[1], "AllDay"));
        var allDay = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Put, path, setup.Speaker.Token, allDayBody));
        Assert.True(allDay.GetProperty("declared").GetBoolean());
        Assert.Equal(["AllDay", "AllDay"], ReadModes(allDay));
    }

    // BR38 và kiểm theo dữ liệu hội nghị: 422 cho chồng / mọi ngày không tham gia; 400 cho khoảng ngoài giờ / thiếu ngày.
    [Fact]
    public async Task InvalidAvailabilityIsRejected()
    {
        var setup = await CreateInvitedSpeakerAsync();
        var path = $"{MePath}/conferences/{setup.ConferenceId}/availability";
        var token = setup.Speaker.Token;

        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Put, path, token, AvailabilityBody(Day(setup.DayIds[0], "Unavailable"), Day(setup.DayIds[1], "Unavailable"))),
            HttpStatusCode.UnprocessableEntity,
            "NoAvailability");
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Put, path, token, AvailabilityBody(Day(setup.DayIds[0], "Ranges", Range("09:00", "10:30"), Range("10:00", "11:00")), Day(setup.DayIds[1], "AllDay"))),
            HttpStatusCode.UnprocessableEntity,
            "AvailabilityOverlap");
        await AssertValidationCodeAsync(
            await _api.SendAsync(HttpMethod.Put, path, token, AvailabilityBody(Day(setup.DayIds[0], "Ranges", Range("16:00", "18:00")), Day(setup.DayIds[1], "AllDay"))),
            "RangeOutsideDay");
        await AssertValidationCodeAsync(
            await _api.SendAsync(HttpMethod.Put, path, token, AvailabilityBody(Day(setup.DayIds[0], "AllDay"))),
            "DaysMismatch");
        await AssertValidationCodeAsync(
            await _api.SendAsync(HttpMethod.Put, path, token, AvailabilityBody(Day(setup.DayIds[0], "Ranges"), Day(setup.DayIds[1], "AllDay"))),
            "RangesRequired");
    }

    // ---------- BTC XEM VÀ SỬA THAY ----------

    // BR36: BTC sửa thay cho người có lời mời (kể cả đã từ chối); người không có lời mời → 404; bảng diễn giả.
    [Fact]
    public async Task OrganizerManagesSpeakerAvailability()
    {
        var setup = await CreateInvitedSpeakerAsync();
        await _api.RespondAsync(setup.Speaker.Token, setup.SessionId, "Declined");
        var speakerPath = $"{ManagePath}/{setup.ConferenceId}/speakers/{setup.Speaker.Id}/availability";
        var stranger = await _api.CreateAccountAsync(RoleCodes.Attendee);

        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Get, $"{ManagePath}/{setup.ConferenceId}/speakers/{stranger.Id}/availability", setup.Owner.Token),
            HttpStatusCode.NotFound,
            "NotFound");
        var body = AvailabilityBody(Day(setup.DayIds[0], "AllDay"), Day(setup.DayIds[1], "Unavailable"));
        var saved = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Put, speakerPath, setup.Owner.Token, body));
        Assert.Equal(["AllDay", "Unavailable"], ReadModes(saved));

        var speakers = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{ManagePath}/{setup.ConferenceId}/speakers", setup.Owner.Token));
        Assert.Equal(1, speakers.GetArrayLength());
        Assert.Equal(setup.Speaker.Email, speakers[0].GetProperty("email").GetString());
        Assert.Equal("Declined", speakers[0].GetProperty("sessions")[0].GetProperty("invitationStatus").GetString());
        Assert.True(speakers[0].GetProperty("availability").GetProperty("declared").GetBoolean());
    }

    // BR26: đổi giờ ngày thì dòng "cả ngày" đổi theo, khoảng khác giữ nguyên. BR25: xóa ngày xóa giờ rảnh của ngày.
    [Fact]
    public async Task DayChangesKeepAvailabilityConsistent()
    {
        var setup = await CreateInvitedSpeakerAsync();
        var path = $"{MePath}/conferences/{setup.ConferenceId}/availability";
        var body = AvailabilityBody(Day(setup.DayIds[0], "AllDay"), Day(setup.DayIds[1], "Ranges", Range("09:00", "10:00")));
        await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Put, path, setup.Speaker.Token, body));

        var daysPath = $"{ManagePath}/{setup.ConferenceId}/days";
        AssertNoContent(await _api.SendAsync(HttpMethod.Put, $"{daysPath}/{setup.DayIds[0]}", setup.Owner.Token, new { date = "2026-12-03", startTime = "08:00", endTime = "16:00" }));
        AssertNoContent(await _api.SendAsync(HttpMethod.Put, $"{daysPath}/{setup.DayIds[1]}", setup.Owner.Token, new { date = "2026-12-04", startTime = "08:00", endTime = "16:00" }));

        var availability = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, setup.Speaker.Token));
        Assert.Equal(["AllDay", "Ranges"], ReadModes(availability));
        Assert.Equal("10:00", availability.GetProperty("days")[1].GetProperty("ranges")[0].GetProperty("endTime").GetString());

        var detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{ManagePath}/{setup.ConferenceId}", setup.Owner.Token));
        Assert.Equal(1, detail.GetProperty("days")[0].GetProperty("availabilityCount").GetInt32());

        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, $"{daysPath}/{setup.DayIds[0]}", setup.Owner.Token));
        availability = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, setup.Speaker.Token));
        Assert.Equal(["Ranges"], ReadModes(availability));
    }

    // ---------- HELPER ----------
    private static object SessionBody(string titleEn, int durationMinutes, Guid? trackId = null)
    {
        return new { titleVi = "Phiên trình bày", titleEn, trackId, durationMinutes };
    }

    private static object Range(string startTime, string endTime)
    {
        return new { startTime, endTime };
    }

    private static object Day(Guid dayId, string mode, params object[] ranges)
    {
        return new { dayId, mode, ranges };
    }

    private static object AvailabilityBody(params object[] days)
    {
        return new { days };
    }

    private static List<string> ReadStrings(JsonElement array)
    {
        var values = new List<string>();
        foreach (var item in array.EnumerateArray())
        {
            values.Add(item.GetString() ?? string.Empty);
        }

        return values;
    }

    private static List<string> ReadModes(JsonElement availability)
    {
        var modes = new List<string>();
        foreach (var day in availability.GetProperty("days").EnumerateArray())
        {
            modes.Add(day.GetProperty("mode").GetString() ?? string.Empty);
        }

        return modes;
    }

    private static JsonElement FindSession(JsonElement conference, Guid sessionId)
    {
        foreach (var session in conference.GetProperty("sessions").EnumerateArray())
        {
            if (session.GetProperty("sessionId").GetGuid() == sessionId)
            {
                return session;
            }
        }

        throw new InvalidOperationException("Session not found in the response.");
    }

    // BTC tạo hội nghị 2 ngày + 1 phiên 90' và mời một diễn giả (lời mời Pending).
    private async Task<InvitedSpeakerSetup> CreateInvitedSpeakerAsync()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var sessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody("First session", 90));
        var speaker = await _api.CreateAccountAsync(RoleCodes.Attendee, "Long");
        await _api.InviteAsync(owner.Token, conferenceId, sessionId, speaker.Email);
        var dayIds = await _api.GetDayIdsAsync(owner.Token, conferenceId);
        return new InvitedSpeakerSetup(owner, speaker, conferenceId, sessionId, dayIds);
    }
}
