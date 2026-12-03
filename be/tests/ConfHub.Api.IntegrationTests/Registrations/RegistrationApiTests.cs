using System.Net;
using System.Text.Json;
using ConfHub.Api.IntegrationTests.Support;
using ConfHub.Application.Common.Time;
using ConfHub.Domain.Accounts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using static ConfHub.Api.IntegrationTests.Support.ConferenceApiDriver;

namespace ConfHub.Api.IntegrationTests.Registrations;

// T4.4: đăng ký (UC12), phiên quan tâm (UC13), duyệt / từ chối / danh sách chờ (UC14), email (BR59).
[Collection(ApiCollectionDefinition.Name)]
public sealed class RegistrationApiTests : IDisposable
{
    private const string OpenDeadline = "2026-12-01T23:59:00+07:00";

    private readonly TestClock _clock;
    private readonly WebApplicationFactory<Program> _webFactory;
    private readonly HttpClient _client;
    private readonly ConferenceApiDriver _api;
    private readonly FakeEmailSender _emails;

    // Cố định giờ nghiệp vụ 05/11/2026 như T4.1; giữ đồng hồ để tua qua hạn đăng ký.
    public RegistrationApiTests(ConfHubApiFactory factory)
    {
        _clock = new TestClock(new DateTimeOffset(2026, 11, 5, 3, 0, 0, TimeSpan.Zero));
        var venueClock = new VenueClock(_clock, TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"));
        _webFactory = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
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

    // ---------- ĐĂNG KÝ (UC12) ----------

    // Không token → 401; hội nghị Nháp → 404; BTC tự đăng ký → 422; qua hạn → 422 RegistrationNotOpen.
    [Fact]
    public async Task RegisterChecksCallerAndConferenceState()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var draftId = await _api.CreateConferenceAsync(owner.Token);
        var draftTicketTypeId = await _api.CreateTicketTypeAsync(owner.Token, draftId, "Vé thường", 0m, 10);
        await AssertProblemAsync(await RegisterAsync(null, draftId, draftTicketTypeId), HttpStatusCode.Unauthorized, "Unauthorized");
        await AssertProblemAsync(await RegisterAsync(attendee.Token, draftId, draftTicketTypeId), HttpStatusCode.NotFound, "NotFound");

        var open = await CreateOpenConferenceAsync(owner, quota: 10);
        await AssertProblemAsync(
            await RegisterAsync(owner.Token, open.ConferenceId, open.TicketTypeId),
            HttpStatusCode.UnprocessableEntity,
            "CannotRegisterOwnConference");

        _clock.Advance(TimeSpan.FromDays(27));
        await AssertProblemAsync(
            await RegisterAsync(attendee.Token, open.ConferenceId, open.TicketTypeId),
            HttpStatusCode.UnprocessableEntity,
            "RegistrationNotOpen");
    }

    // Cần duyệt: còn chỗ → Pending (không email); hết chỗ → Waitlisted vị trí 1, 2; đăng ký lại → 409.
    [Fact]
    public async Task RegisterHoldsSeatsThenWaitlists()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var open = await CreateOpenConferenceAsync(owner, quota: 1);
        var first = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var second = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var third = await _api.CreateAccountAsync(RoleCodes.Attendee);

        var firstResponse = await RegisterAsync(first.Token, open.ConferenceId, open.TicketTypeId);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal($"/api/me/registrations/{open.ConferenceId}", firstResponse.Headers.Location?.OriginalString);
        var firstBody = await ReadJsonAsync(firstResponse);
        Assert.Equal("Pending", firstBody.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, firstBody.GetProperty("waitlistPosition").ValueKind);

        var secondBody = await ReadCreatedJsonAsync(await RegisterAsync(second.Token, open.ConferenceId, open.TicketTypeId));
        var thirdBody = await ReadCreatedJsonAsync(await RegisterAsync(third.Token, open.ConferenceId, open.TicketTypeId));
        Assert.Equal("Waitlisted", secondBody.GetProperty("status").GetString());
        Assert.Equal(1, secondBody.GetProperty("waitlistPosition").GetInt32());
        Assert.Equal(2, thirdBody.GetProperty("waitlistPosition").GetInt32());

        await AssertProblemAsync(
            await RegisterAsync(first.Token, open.ConferenceId, open.TicketTypeId),
            HttpStatusCode.Conflict,
            "AlreadyRegistered");
        Assert.Empty(_emails.SentTo(first.Email, FakeEmailSender.RegistrationApprovedKind));

        var ticketTypes = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{ManagePath}/{open.ConferenceId}/ticket-types", owner.Token));
        Assert.Equal(1, ticketTypes[0].GetProperty("heldCount").GetInt32());
        Assert.Equal(3, ticketTypes[0].GetProperty("registrationCount").GetInt32());
        Assert.Equal(2, ticketTypes[0].GetProperty("waitlistCount").GetInt32());
    }

    // Không cần duyệt → Approved ngay và có email xác nhận (qua outbox + consumer).
    [Fact]
    public async Task RegisterWithoutApprovalIsApprovedAndEmailed()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var open = await CreateOpenConferenceAsync(owner, quota: 10, requireApproval: false);
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);

        var body = await ReadCreatedJsonAsync(await RegisterAsync(attendee.Token, open.ConferenceId, open.TicketTypeId));

        Assert.Equal("Approved", body.GetProperty("status").GetString());
        Assert.Single(await _emails.WaitForAsync(attendee.Email, FakeEmailSender.RegistrationApprovedKind));
    }

    // Loại vé / phiên của hội nghị khác là lỗi dữ liệu nhập (400 theo trường).
    [Fact]
    public async Task RegisterRejectsTicketTypeAndSessionOfAnotherConference()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var open = await CreateOpenConferenceAsync(owner, quota: 10);
        var other = await CreateOpenConferenceAsync(owner, quota: 10);
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);

        await AssertValidationCodeAsync(
            await RegisterAsync(attendee.Token, open.ConferenceId, other.TicketTypeId),
            "TicketTypeNotInConference");
        await AssertValidationCodeAsync(
            await RegisterAsync(attendee.Token, open.ConferenceId, open.TicketTypeId, sessionIds: [other.SessionId]),
            "SessionNotInConference");
        await AssertValidationCodeAsync(
            await RegisterAsync(attendee.Token, open.ConferenceId, open.TicketTypeId, dietType: "vegan"),
            "InvalidDiet");
    }

    // BR52: hai người cùng giành chỗ cuối → đúng một người giữ chỗ, người kia chờ hoặc nhận 409; không vượt số vé.
    [Fact]
    public async Task ParallelRegistrationsNeverExceedQuota()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var open = await CreateOpenConferenceAsync(owner, quota: 1);
        var first = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var second = await _api.CreateAccountAsync(RoleCodes.Attendee);

        var responses = await Task.WhenAll(
            RegisterAsync(first.Token, open.ConferenceId, open.TicketTypeId),
            RegisterAsync(second.Token, open.ConferenceId, open.TicketTypeId));

        var pendingCount = 0;
        foreach (var response in responses)
        {
            var body = await ReadJsonAsync(response);
            if (response.StatusCode == HttpStatusCode.Created)
            {
                var status = body.GetProperty("status").GetString();
                Assert.True(status == "Pending" || status == "Waitlisted", body.ToString());
                if (status == "Pending")
                {
                    pendingCount++;
                }
            }
            else
            {
                Assert.True(response.StatusCode == HttpStatusCode.Conflict, body.ToString());
                Assert.Equal("ConcurrencyConflict", body.GetProperty("code").GetString());
            }
        }

        Assert.Equal(1, pendingCount);
        var ticketTypes = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{ManagePath}/{open.ConferenceId}/ticket-types", owner.Token));
        Assert.Equal(1, ticketTypes[0].GetProperty("heldCount").GetInt32());
    }

    // ---------- ĐĂNG KÝ CỦA TÔI (UC12, UC13) ----------

    // Danh sách, chi tiết; sửa chế độ ăn / phiên quan tâm → đọc lại đúng; người chưa đăng ký → 404.
    [Fact]
    public async Task MyRegistrationCanBeReadAndEdited()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var open = await CreateOpenConferenceAsync(owner, quota: 10);
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var stranger = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await ReadCreatedJsonAsync(await RegisterAsync(attendee.Token, open.ConferenceId, open.TicketTypeId, sessionIds: [open.SessionId]));
        var path = $"/api/me/registrations/{open.ConferenceId}";

        var list = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, "/api/me/registrations", attendee.Token));
        var item = Assert.Single(list.EnumerateArray());
        Assert.Equal(open.ConferenceId, item.GetProperty("conferenceId").GetGuid());
        Assert.Equal("Pending", item.GetProperty("status").GetString());

        var preferences = new { dietType = "Vegetarian", allergies = new[] { "Peanut", "Seafood" } };
        AssertNoContent(await _api.SendAsync(HttpMethod.Put, path, attendee.Token, preferences));
        AssertNoContent(await _api.SendAsync(HttpMethod.Put, $"{path}/interests", attendee.Token, new { sessionIds = Array.Empty<Guid>() }));

        var detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, attendee.Token));
        Assert.Equal("Vegetarian", detail.GetProperty("dietType").GetString());
        Assert.Equal(new List<string> { "Seafood", "Peanut" }, ReadStrings(detail.GetProperty("allergies")));
        Assert.Equal(0, detail.GetProperty("interestSessionIds").GetArrayLength());
        Assert.True(detail.GetProperty("canEdit").GetBoolean());

        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path, stranger.Token), HttpStatusCode.NotFound, "NotFound");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Put, path, stranger.Token, preferences), HttpStatusCode.NotFound, "NotFound");
    }

    // BR55: qua hạn đăng ký thì không sửa chế độ ăn / phiên quan tâm nữa.
    [Fact]
    public async Task MyRegistrationIsLockedAfterDeadline()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var open = await CreateOpenConferenceAsync(owner, quota: 10);
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await ReadCreatedJsonAsync(await RegisterAsync(attendee.Token, open.ConferenceId, open.TicketTypeId));
        var path = $"/api/me/registrations/{open.ConferenceId}";

        _clock.Advance(TimeSpan.FromDays(27));

        var detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, attendee.Token));
        Assert.False(detail.GetProperty("canEdit").GetBoolean());
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Put, $"{path}/interests", attendee.Token, new { sessionIds = new[] { open.SessionId } }),
            HttpStatusCode.UnprocessableEntity,
            "RegistrationNotOpen");
    }

    // ---------- BTC: DANH SÁCH, DUYỆT, TỪ CHỐI (UC14) ----------

    // Không token → 401, không có quyền → 403, BTC khác → 404.
    [Fact]
    public async Task ManageRegistrationsRequirePermissionAndOwnership()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var otherOrganizer = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var open = await CreateOpenConferenceAsync(owner, quota: 10);
        var path = $"{ManagePath}/{open.ConferenceId}/registrations";

        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path, null), HttpStatusCode.Unauthorized, "Unauthorized");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path, attendee.Token), HttpStatusCode.Forbidden, "Forbidden");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path, otherOrganizer.Token), HttpStatusCode.NotFound, "NotFound");
        var ids = new { registrationIds = new[] { Guid.NewGuid() } };
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Post, $"{path}/approve", otherOrganizer.Token, ids), HttpStatusCode.NotFound, "NotFound");
    }

    // Lọc theo trạng thái (mặc định Pending), tìm theo email; số đếm và suất ăn của người đang giữ chỗ.
    [Fact]
    public async Task ManageListFiltersAndSummarizes()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var open = await CreateOpenConferenceAsync(owner, quota: 2);
        var first = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var second = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var third = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await ReadCreatedJsonAsync(await RegisterAsync(first.Token, open.ConferenceId, open.TicketTypeId, dietType: "Vegetarian", allergies: ["Peanut"]));
        await ReadCreatedJsonAsync(await RegisterAsync(second.Token, open.ConferenceId, open.TicketTypeId));
        await ReadCreatedJsonAsync(await RegisterAsync(third.Token, open.ConferenceId, open.TicketTypeId, dietType: "Vegetarian"));
        var path = $"{ManagePath}/{open.ConferenceId}/registrations";

        var pending = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, owner.Token));
        Assert.Equal(2, pending.GetProperty("total").GetInt32());
        Assert.Equal(2, pending.GetProperty("counts").GetProperty("pending").GetInt32());
        Assert.Equal(1, pending.GetProperty("counts").GetProperty("waitlisted").GetInt32());
        var meals = pending.GetProperty("meals");
        Assert.Equal(1, meals.GetProperty("regular").GetInt32());
        Assert.Equal(1, meals.GetProperty("vegetarian").GetInt32());
        Assert.Equal(1, meals.GetProperty("peanut").GetInt32());

        var all = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{path}?status=All", owner.Token));
        Assert.Equal(3, all.GetProperty("total").GetInt32());

        var waitlisted = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{path}?status=Waitlisted", owner.Token));
        var waitlistedItem = Assert.Single(waitlisted.GetProperty("items").EnumerateArray());
        Assert.Equal(third.Email, waitlistedItem.GetProperty("email").GetString());
        Assert.Equal(1, waitlistedItem.GetProperty("waitlistPosition").GetInt32());

        var search = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{path}?status=All&q={Uri.EscapeDataString(second.Email)}", owner.Token));
        Assert.Equal(second.Email, Assert.Single(search.GetProperty("items").EnumerateArray()).GetProperty("email").GetString());

        await AssertValidationCodeAsync(await _api.SendAsync(HttpMethod.Get, $"{path}?status=Unknown", owner.Token), "InvalidStatus");
    }

    // BR57: duyệt nhiều dòng — dòng không còn Pending / Id lạ bị bỏ qua; người được duyệt nhận email.
    [Fact]
    public async Task ApproveSkipsRowsThatAreNotPending()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var open = await CreateOpenConferenceAsync(owner, quota: 1);
        var first = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var second = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await ReadCreatedJsonAsync(await RegisterAsync(first.Token, open.ConferenceId, open.TicketTypeId));
        await ReadCreatedJsonAsync(await RegisterAsync(second.Token, open.ConferenceId, open.TicketTypeId));
        var registrationIds = await ReadRegistrationIdsAsync(owner.Token, open.ConferenceId);
        var path = $"{ManagePath}/{open.ConferenceId}/registrations";

        var ids = new List<Guid>(registrationIds.Values) { Guid.NewGuid() };
        var result = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, $"{path}/approve", owner.Token, new { registrationIds = ids }));

        Assert.Equal(1, result.GetProperty("changedCount").GetInt32());
        Assert.Equal(2, result.GetProperty("skippedCount").GetInt32());
        Assert.Single(await _emails.WaitForAsync(first.Email, FakeEmailSender.RegistrationApprovedKind));
        var detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"/api/me/registrations/{open.ConferenceId}", first.Token));
        Assert.Equal("Approved", detail.GetProperty("status").GetString());
    }

    // BR51: từ chối người giữ chỗ → nhả chỗ → người chờ lâu nhất được đôn; người bị từ chối nhận email.
    [Fact]
    public async Task RejectReleasesSeatAndPromotesWaitlist()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var open = await CreateOpenConferenceAsync(owner, quota: 1);
        var first = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var second = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var third = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await ReadCreatedJsonAsync(await RegisterAsync(first.Token, open.ConferenceId, open.TicketTypeId));
        await ReadCreatedJsonAsync(await RegisterAsync(second.Token, open.ConferenceId, open.TicketTypeId));
        await ReadCreatedJsonAsync(await RegisterAsync(third.Token, open.ConferenceId, open.TicketTypeId));
        var registrationIds = await ReadRegistrationIdsAsync(owner.Token, open.ConferenceId);
        var path = $"{ManagePath}/{open.ConferenceId}/registrations";

        var body = new { registrationIds = new[] { registrationIds[first.Email] } };
        var result = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, $"{path}/reject", owner.Token, body));

        Assert.Equal(1, result.GetProperty("changedCount").GetInt32());
        Assert.Equal(1, result.GetProperty("promotedCount").GetInt32());
        Assert.Equal("Pending", await ReadMyStatusAsync(second.Token, open.ConferenceId));
        Assert.Equal("Waitlisted", await ReadMyStatusAsync(third.Token, open.ConferenceId));
        Assert.Equal("Rejected", await ReadMyStatusAsync(first.Token, open.ConferenceId));
        Assert.Single(await _emails.WaitForAsync(first.Email, FakeEmailSender.RegistrationRejectedKind));
    }

    // ---------- LOẠI VÉ ĐÃ CÓ ĐĂNG KÝ (BR44, BR51) ----------

    // Tăng số vé → đôn đủ người chờ; đổi giá / xóa loại vé đã có đăng ký → 409 TicketTypeInUse.
    [Fact]
    public async Task TicketTypeWithRegistrationsIsProtected()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var open = await CreateOpenConferenceAsync(owner, quota: 1);
        var first = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var second = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var third = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await ReadCreatedJsonAsync(await RegisterAsync(first.Token, open.ConferenceId, open.TicketTypeId));
        await ReadCreatedJsonAsync(await RegisterAsync(second.Token, open.ConferenceId, open.TicketTypeId));
        await ReadCreatedJsonAsync(await RegisterAsync(third.Token, open.ConferenceId, open.TicketTypeId));
        var path = $"{ManagePath}/{open.ConferenceId}/ticket-types/{open.TicketTypeId}";

        var newPrice = new { nameVi = "Vé thường", nameEn = "Ticket", price = 50_000m, quota = 1 };
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Put, path, owner.Token, newPrice), HttpStatusCode.Conflict, "TicketTypeInUse");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Delete, path, owner.Token), HttpStatusCode.Conflict, "TicketTypeInUse");

        var moreSeats = new { nameVi = "Vé thường", nameEn = "Ticket", price = 0m, quota = 5 };
        var result = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Put, path, owner.Token, moreSeats));
        Assert.Equal(2, result.GetProperty("promotedCount").GetInt32());
        Assert.Equal("Pending", await ReadMyStatusAsync(third.Token, open.ConferenceId));
    }

    // ---------- TRANG CÔNG KHAI CÓ TOKEN, PHIÊN CỦA BTC ----------

    // Có token: chi tiết trả myRegistration + số người chờ, chương trình trả phiên quan tâm; không token → null.
    [Fact]
    public async Task PublicPagesShowCallerRegistrationWhenTokenIsSent()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var open = await CreateOpenConferenceAsync(owner, quota: 1);
        var first = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var second = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await ReadCreatedJsonAsync(await RegisterAsync(first.Token, open.ConferenceId, open.TicketTypeId));
        await ReadCreatedJsonAsync(await RegisterAsync(second.Token, open.ConferenceId, open.TicketTypeId, sessionIds: [open.SessionId]));
        var detailPath = $"/api/conferences/{open.ConferenceId}";

        var anonymous = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, detailPath, null));
        Assert.Equal(JsonValueKind.Null, anonymous.GetProperty("myRegistration").ValueKind);
        var ticketType = anonymous.GetProperty("ticketTypes")[0];
        Assert.Equal(0, ticketType.GetProperty("remaining").GetInt32());
        Assert.Equal(1, ticketType.GetProperty("waitlistCount").GetInt32());

        var mine = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, detailPath, second.Token));
        Assert.Equal("Waitlisted", mine.GetProperty("myRegistration").GetProperty("status").GetString());
        Assert.Equal(1, mine.GetProperty("myRegistration").GetProperty("waitlistPosition").GetInt32());

        var anonymousProgram = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{detailPath}/program", null));
        Assert.Equal(JsonValueKind.Null, anonymousProgram.GetProperty("myInterestSessionIds").ValueKind);
        Assert.False(anonymousProgram.GetProperty("canEditInterests").GetBoolean());

        var myProgram = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{detailPath}/program", second.Token));
        Assert.Equal(open.SessionId, Assert.Single(myProgram.GetProperty("myInterestSessionIds").EnumerateArray()).GetGuid());
        Assert.True(myProgram.GetProperty("canEditInterests").GetBoolean());
    }

    // BR61: BTC thấy số người quan tâm từng phiên; xóa phiên có người quan tâm vẫn được, dấu quan tâm mất theo.
    [Fact]
    public async Task SessionsShowInterestCountAndCanBeDeleted()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var open = await CreateOpenConferenceAsync(owner, quota: 10);
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await ReadCreatedJsonAsync(await RegisterAsync(attendee.Token, open.ConferenceId, open.TicketTypeId, sessionIds: [open.SessionId]));
        var sessionsPath = $"{ManagePath}/{open.ConferenceId}/sessions";

        var sessions = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, sessionsPath, owner.Token));
        Assert.Equal(1, sessions[0].GetProperty("interestCount").GetInt32());
        var detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{sessionsPath}/{open.SessionId}", owner.Token));
        Assert.Equal(1, detail.GetProperty("interestCount").GetInt32());

        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, $"{sessionsPath}/{open.SessionId}", owner.Token));
        var mine = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"/api/me/registrations/{open.ConferenceId}", attendee.Token));
        Assert.Equal(0, mine.GetProperty("interestSessionIds").GetArrayLength());
    }

    // ---------- HELPER ----------
    private static async Task<JsonElement> ReadCreatedJsonAsync(HttpResponseMessage response)
    {
        var body = await ReadJsonAsync(response);
        Assert.True(response.StatusCode == HttpStatusCode.Created, body.ToString());
        return body;
    }

    private static List<string> ReadStrings(JsonElement array)
    {
        var values = new List<string>();
        foreach (var value in array.EnumerateArray())
        {
            values.Add(value.GetString() ?? string.Empty);
        }

        return values;
    }

    private async Task<HttpResponseMessage> RegisterAsync(
        string? token,
        Guid conferenceId,
        Guid ticketTypeId,
        string dietType = "Regular",
        string[]? allergies = null,
        Guid[]? sessionIds = null)
    {
        var body = new { ticketTypeId, dietType, allergies = allergies ?? [], sessionIds = sessionIds ?? [] };
        return await _api.SendAsync(HttpMethod.Post, $"/api/conferences/{conferenceId}/registrations", token, body);
    }

    private async Task<string?> ReadMyStatusAsync(string token, Guid conferenceId)
    {
        var detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"/api/me/registrations/{conferenceId}", token));
        return detail.GetProperty("status").GetString();
    }

    // Email → Id đăng ký, đọc từ danh sách của BTC (mọi trạng thái).
    private async Task<Dictionary<string, Guid>> ReadRegistrationIdsAsync(string token, Guid conferenceId)
    {
        var page = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{ManagePath}/{conferenceId}/registrations?status=All", token));
        var registrationIds = new Dictionary<string, Guid>();
        foreach (var item in page.GetProperty("items").EnumerateArray())
        {
            registrationIds[item.GetProperty("email").GetString() ?? string.Empty] = item.GetProperty("id").GetGuid();
        }

        return registrationIds;
    }

    // Hội nghị đã mở đăng ký: một loại vé (giá 0), một phiên; cần duyệt theo tham số.
    private async Task<OpenConference> CreateOpenConferenceAsync(TestAccount owner, int quota, bool requireApproval = true)
    {
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        if (!requireApproval)
        {
            var details = new
            {
                nameVi = "Công nghệ Xanh 2026",
                nameEn = "Green Tech 2026",
                venue = "Hà Nội",
                registrationCloseAt = OpenDeadline,
                requireApproval = false
            };
            AssertNoContent(await _api.SendAsync(HttpMethod.Put, $"{ManagePath}/{conferenceId}", owner.Token, details));
        }

        var ticketTypeId = await _api.CreateTicketTypeAsync(owner.Token, conferenceId, "Vé thường", 0m, quota);
        var session = new { titleVi = "AI trong nông nghiệp", titleEn = "AI in agriculture", durationMinutes = 60 };
        var sessionId = await _api.CreateSessionAsync(owner.Token, conferenceId, session);
        await _api.OpenRegistrationAsync(owner.Token, conferenceId, OpenDeadline);
        return new OpenConference(conferenceId, ticketTypeId, sessionId);
    }

    private sealed record OpenConference(Guid ConferenceId, Guid TicketTypeId, Guid SessionId);
}
