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
public sealed class ConferenceSessionApiTests : IDisposable
{
    private readonly ConfHubApiFactory _databaseFactory;
    private readonly WebApplicationFactory<Program> _webFactory;
    private readonly HttpClient _client;
    private readonly ConferenceApiDriver _api;

    // Cố định giờ nghiệp vụ G3 như ConferenceApiTests; đồng hồ JWT giữ nguyên.
    public ConferenceSessionApiTests(ConfHubApiFactory factory)
    {
        _databaseFactory = factory;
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

    // ---------- QUYỀN VÀ CHỦ SỞ HỮU ----------

    // Không token → 401; tài khoản không có quyền BTC → 403 trên cả endpoint phiên và diễn giả.
    [Theory]
    [InlineData("/sessions")]
    [InlineData("/speakers")]
    public async Task ManageEndpointsRequireAuthenticationAndPermission(string suffix)
    {
        var path = $"{ManagePath}/00000000-0000-0000-0000-000000000001{suffix}";
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path, null), HttpStatusCode.Unauthorized, "Unauthorized");
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path, attendee.Token), HttpStatusCode.Forbidden, "Forbidden");
    }

    // BR16: BTC khác thấy 404 với phiên, lời mời, bảng diễn giả của hội nghị không phải của mình.
    [Fact]
    public async Task AnotherOrganizerSeesNotFound()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var sessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody());
        var other = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var path = $"{ManagePath}/{conferenceId}";

        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path + "/sessions", other.Token), HttpStatusCode.NotFound, "NotFound");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Post, path + "/sessions", other.Token, SessionBody()), HttpStatusCode.NotFound, "NotFound");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Post, $"{path}/sessions/{sessionId}/speakers", other.Token, new { email = owner.Email }), HttpStatusCode.NotFound, "NotFound");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path + "/speakers", other.Token), HttpStatusCode.NotFound, "NotFound");
    }

    // ---------- PHIÊN ----------

    // Tạo, đọc, sửa, xóa phiên; phiên của hội nghị khác trả 404.
    [Fact]
    public async Task SessionLifecycleWorks()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var otherConferenceId = await _api.CreateConferenceAsync(owner.Token);
        var sessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody(abstractVi: " Tóm tắt ", abstractEn: " Abstract "));
        var path = $"{ManagePath}/{conferenceId}/sessions/{sessionId}";

        var detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, owner.Token));
        Assert.Equal("AI in agriculture", detail.GetProperty("titleEn").GetString());
        Assert.Equal("Tóm tắt", detail.GetProperty("abstractVi").GetString());
        Assert.Equal(90, detail.GetProperty("durationMinutes").GetInt32());

        var otherPath = $"{ManagePath}/{otherConferenceId}/sessions/{sessionId}";
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, otherPath, owner.Token), HttpStatusCode.NotFound, "NotFound");

        AssertNoContent(await _api.SendAsync(HttpMethod.Put, path, owner.Token, SessionBody(titleEn: "Smart farming", durationMinutes: 60)));
        detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, owner.Token));
        Assert.Equal("Smart farming", detail.GetProperty("titleEn").GetString());
        Assert.Equal(60, detail.GetProperty("durationMinutes").GetInt32());

        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, path, owner.Token));
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path, owner.Token), HttpStatusCode.NotFound, "NotFound");
    }

    // BR17, BR18, BR29 qua validator; track của hội nghị khác → 400 TrackNotInConference.
    [Fact]
    public async Task InvalidSessionInputReturnsValidation()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var otherConferenceId = await _api.CreateConferenceAsync(owner.Token);
        var otherTrackId = await ReadCreatedIdAsync(await _api.SendAsync(
            HttpMethod.Post, $"{ManagePath}/{otherConferenceId}/tracks", owner.Token, new { nameVi = "Kinh tế", nameEn = "Economics" }));
        var path = $"{ManagePath}/{conferenceId}/sessions";

        await AssertValidationCodeAsync(await _api.SendAsync(HttpMethod.Post, path, owner.Token, SessionBody(titleEn: " ")), "TitleEnLength");
        await AssertValidationCodeAsync(await _api.SendAsync(HttpMethod.Post, path, owner.Token, SessionBody(durationMinutes: 50)), "DurationStep");
        await AssertValidationCodeAsync(await _api.SendAsync(HttpMethod.Post, path, owner.Token, SessionBody(abstractVi: "Chỉ tiếng Việt")), "TranslationRequired");
        await AssertValidationCodeAsync(await _api.SendAsync(HttpMethod.Post, path, owner.Token, SessionBody(trackId: otherTrackId)), "TrackNotInConference");
    }

    // BR28: không xóa được track đang có phiên dùng; hết phiên thì xóa được.
    [Fact]
    public async Task TrackInUseCannotBeDeleted()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var trackPath = $"{ManagePath}/{conferenceId}/tracks";
        var trackId = await ReadCreatedIdAsync(await _api.SendAsync(HttpMethod.Post, trackPath, owner.Token, new { nameVi = "Công nghệ", nameEn = "Technology" }));
        var sessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody(trackId: trackId));

        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Delete, $"{trackPath}/{trackId}", owner.Token), HttpStatusCode.Conflict, "TrackInUse");
        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, $"{ManagePath}/{conferenceId}/sessions/{sessionId}", owner.Token));
        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, $"{trackPath}/{trackId}", owner.Token));
    }

    // BR30: cảnh báo phòng, khoảng liền, chưa ai nhận lời; nhận lời xong thì hết NoAcceptedSpeaker.
    [Fact]
    public async Task SessionListShowsWarnings()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var conferencePath = $"{ManagePath}/{conferenceId}";
        await ReadCreatedIdAsync(await _api.SendAsync(HttpMethod.Post, conferencePath + "/rooms", owner.Token, new { name = "P101", capacity = 100 }));

        // Mỗi ngày có 2 khung nghỉ → khoảng liền dài nhất 10:15–14:00 = 225 phút.
        foreach (var dayId in await _api.GetDayIdsAsync(owner.Token, conferenceId))
        {
            await ReadCreatedIdAsync(await _api.SendAsync(HttpMethod.Post, $"{conferencePath}/days/{dayId}/breaks", owner.Token, new { name = "Trà sáng", startTime = "10:00", endTime = "10:15" }));
            await ReadCreatedIdAsync(await _api.SendAsync(HttpMethod.Post, $"{conferencePath}/days/{dayId}/breaks", owner.Token, new { name = "Trà chiều", startTime = "14:00", endTime = "14:15" }));
        }

        var sessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody(durationMinutes: 240, expectedSize: 200));
        var session = await GetSingleSessionAsync(owner.Token, conferenceId);
        Assert.Equal(["NoRoomBigEnough", "NoSlotLongEnough", "NoAcceptedSpeaker"], ReadWarnings(session));

        var speaker = await _api.CreateAccountAsync(RoleCodes.Attendee, "Long");
        await _api.InviteAsync(owner.Token, conferenceId, sessionId, speaker.Email);
        await _api.RespondAsync(speaker.Token, sessionId, "Accepted");
        session = await GetSingleSessionAsync(owner.Token, conferenceId);
        Assert.DoesNotContain("NoAcceptedSpeaker", ReadWarnings(session));
        Assert.Equal("Accepted", session.GetProperty("speakers")[0].GetProperty("invitationStatus").GetString());
    }

    // ---------- MỜI DIỄN GIẢ ----------

    // BR32, BR33: chỉ tài khoản Active; mời trùng 409; email mời gửi qua outbox.
    [Fact]
    public async Task InviteChecksAccountDuplicateAndSendsEmail()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var sessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody(titleEn: "Invite email session"));
        var path = $"{ManagePath}/{conferenceId}/sessions/{sessionId}/speakers";

        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Post, path, owner.Token, new { email = "khongco@vidu.com" }), HttpStatusCode.UnprocessableEntity, "SpeakerAccountNotFound");
        var unverifiedEmail = await _api.CreateUnverifiedEmailAsync();
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Post, path, owner.Token, new { email = unverifiedEmail }), HttpStatusCode.UnprocessableEntity, "SpeakerAccountNotFound");
        await AssertValidationCodeAsync(await _api.SendAsync(HttpMethod.Post, path, owner.Token, new { email = "khong-phai-email" }), "EmailValidator");

        var speaker = await _api.CreateAccountAsync(RoleCodes.Attendee, "Long");
        var speakerId = await _api.InviteAsync(owner.Token, conferenceId, sessionId, " " + speaker.Email.ToUpperInvariant() + " ");
        Assert.Equal(speaker.Id, speakerId);
        var sent = await _databaseFactory.EmailSender.WaitForAsync(speaker.Email, FakeEmailSender.SpeakerInvitationKind);
        Assert.Equal("Invite email session", Assert.Single(sent).Token);

        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Post, path, owner.Token, new { email = speaker.Email }), HttpStatusCode.Conflict, "SpeakerAlreadyInvited");
    }

    // BR32: tối đa 5 diễn giả mỗi phiên.
    [Fact]
    public async Task SixthSpeakerIsRejected()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var sessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody());
        for (var index = 0; index < 5; index++)
        {
            var speaker = await _api.CreateAccountAsync(RoleCodes.Attendee);
            await _api.InviteAsync(owner.Token, conferenceId, sessionId, speaker.Email);
        }

        var sixth = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var path = $"{ManagePath}/{conferenceId}/sessions/{sessionId}/speakers";
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Post, path, owner.Token, new { email = sixth.Email }), HttpStatusCode.UnprocessableEntity, "TooManySpeakers");
    }

    // Mời lại chỉ sau khi từ chối, gửi lại email; gỡ người không có trong phiên → 404.
    [Fact]
    public async Task ReinviteAndRemoveFollowInvitationStatus()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var sessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody());
        var speaker = await _api.CreateAccountAsync(RoleCodes.Attendee, "Long");
        await _api.InviteAsync(owner.Token, conferenceId, sessionId, speaker.Email);
        var speakerPath = $"{ManagePath}/{conferenceId}/sessions/{sessionId}/speakers/{speaker.Id}";

        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Post, speakerPath + "/reinvite", owner.Token), HttpStatusCode.UnprocessableEntity, "InvalidInvitationStatus");
        await _api.RespondAsync(speaker.Token, sessionId, "Declined");
        AssertNoContent(await _api.SendAsync(HttpMethod.Post, speakerPath + "/reinvite", owner.Token));
        var detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{ManagePath}/{conferenceId}/sessions/{sessionId}", owner.Token));
        Assert.Equal("Pending", detail.GetProperty("speakers")[0].GetProperty("invitationStatus").GetString());
        Assert.Equal(speaker.Email, detail.GetProperty("speakers")[0].GetProperty("email").GetString());
        Assert.Equal(2, (await _databaseFactory.EmailSender.WaitForAsync(speaker.Email, FakeEmailSender.SpeakerInvitationKind, 2)).Count);

        var strangerPath = $"{ManagePath}/{conferenceId}/sessions/{sessionId}/speakers/{owner.Id}";
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Delete, strangerPath, owner.Token), HttpStatusCode.NotFound, "NotFound");
        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, speakerPath, owner.Token));
        detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{ManagePath}/{conferenceId}/sessions/{sessionId}", owner.Token));
        Assert.Equal(0, detail.GetProperty("speakers").GetArrayLength());
    }

    // BR35: gỡ người còn Pending / Accepted thì gửi email báo gỡ; gỡ người đã từ chối thì không.
    [Fact]
    public async Task RemovingActiveSpeakerSendsEmailButDeclinedDoesNot()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var sessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody());
        var declinedSpeaker = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var acceptedSpeaker = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await _api.InviteAsync(owner.Token, conferenceId, sessionId, declinedSpeaker.Email);
        await _api.InviteAsync(owner.Token, conferenceId, sessionId, acceptedSpeaker.Email);
        await _api.RespondAsync(declinedSpeaker.Token, sessionId, "Declined");
        await _api.RespondAsync(acceptedSpeaker.Token, sessionId, "Accepted");
        var speakersPath = $"{ManagePath}/{conferenceId}/sessions/{sessionId}/speakers";

        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, $"{speakersPath}/{declinedSpeaker.Id}", owner.Token));
        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, $"{speakersPath}/{acceptedSpeaker.Id}", owner.Token));

        var emailSender = _databaseFactory.EmailSender;
        var removedEmails = await emailSender.WaitForAsync(acceptedSpeaker.Email, FakeEmailSender.SpeakerRemovedKind);
        Assert.Equal("AI in agriculture", Assert.Single(removedEmails).Token);
        Assert.Empty(emailSender.SentTo(declinedSpeaker.Email, FakeEmailSender.SpeakerRemovedKind));
    }

    // Danh sách hội nghị: một người ở 2 phiên chỉ đếm 1 lần.
    [Fact]
    public async Task ConferenceListCountsSessionsAndDistinctSpeakers()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var firstSessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody());
        var secondSessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody(titleEn: "Second session"));
        var acceptingSpeaker = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var pendingSpeaker = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await _api.InviteAsync(owner.Token, conferenceId, firstSessionId, acceptingSpeaker.Email);
        await _api.InviteAsync(owner.Token, conferenceId, secondSessionId, acceptingSpeaker.Email);
        await _api.InviteAsync(owner.Token, conferenceId, secondSessionId, pendingSpeaker.Email);
        await _api.RespondAsync(acceptingSpeaker.Token, firstSessionId, "Accepted");

        var list = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, ManagePath, owner.Token));
        var item = list[0];
        Assert.Equal(2, item.GetProperty("sessionCount").GetInt32());
        Assert.Equal(2, item.GetProperty("invitedSpeakerCount").GetInt32());
        Assert.Equal(1, item.GetProperty("acceptedSpeakerCount").GetInt32());
    }

    // ---------- HELPER ----------
    private static object SessionBody(
        string titleEn = "AI in agriculture",
        string? abstractVi = null,
        string? abstractEn = null,
        Guid? trackId = null,
        int durationMinutes = 90,
        int? expectedSize = null)
    {
        return new
        {
            titleVi = "AI trong nông nghiệp",
            titleEn,
            abstractVi,
            abstractEn,
            trackId,
            durationMinutes,
            expectedSize
        };
    }

    private static List<string> ReadWarnings(JsonElement session)
    {
        var warnings = new List<string>();
        foreach (var warning in session.GetProperty("warnings").EnumerateArray())
        {
            warnings.Add(warning.GetString() ?? string.Empty);
        }

        return warnings;
    }

    private async Task<JsonElement> GetSingleSessionAsync(string token, Guid conferenceId)
    {
        var sessions = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{ManagePath}/{conferenceId}/sessions", token));
        Assert.Equal(1, sessions.GetArrayLength());
        return sessions[0];
    }
}
