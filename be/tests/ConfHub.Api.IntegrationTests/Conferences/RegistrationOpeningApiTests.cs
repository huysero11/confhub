using System.Net;
using ConfHub.Api.IntegrationTests.Support;
using ConfHub.Application.Common.Time;
using ConfHub.Domain.Accounts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using static ConfHub.Api.IntegrationTests.Support.ConferenceApiDriver;

namespace ConfHub.Api.IntegrationTests.Conferences;

// T4.1: loại vé (UC09), mở / gia hạn / đóng / mở lại đăng ký (BR45, BR46), trạng thái hiệu lực (BR42).
[Collection(ApiCollectionDefinition.Name)]
public sealed class RegistrationOpeningApiTests : IDisposable
{
    private const string OpenDeadline = "2026-12-01T23:59:00+07:00";

    private readonly TestClock _clock;
    private readonly WebApplicationFactory<Program> _webFactory;
    private readonly HttpClient _client;
    private readonly ConferenceApiDriver _api;

    // Cố định giờ nghiệp vụ 05/11/2026 như các test G3; giữ đồng hồ để tua qua hạn đăng ký.
    public RegistrationOpeningApiTests(ConfHubApiFactory factory)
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

    // ---------- QUYỀN VÀ CHỦ SỞ HỮU ----------

    // Không token → 401; tài khoản không phải BTC → 403 ở cả loại vé và mở đăng ký.
    [Theory]
    [InlineData("/ticket-types", "GET")]
    [InlineData("/registration/open", "POST")]
    [InlineData("/registration/close", "POST")]
    public async Task ManageEndpointsRequireAuthenticationAndPermission(string suffix, string method)
    {
        var path = $"{ManagePath}/00000000-0000-0000-0000-000000000001{suffix}";
        var httpMethod = new HttpMethod(method);
        var body = new { registrationCloseAt = OpenDeadline };
        await AssertProblemAsync(await _api.SendAsync(httpMethod, path, null, body), HttpStatusCode.Unauthorized, "Unauthorized");
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);
        await AssertProblemAsync(await _api.SendAsync(httpMethod, path, attendee.Token, body), HttpStatusCode.Forbidden, "Forbidden");
    }

    // BR16: BTC khác thấy 404 với loại vé và mở đăng ký của hội nghị không phải của mình.
    [Fact]
    public async Task AnotherOrganizerSeesNotFound()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var ticketTypeId = await _api.CreateTicketTypeAsync(owner.Token, conferenceId, "Vé thường", 300_000m, 250);
        var other = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var path = $"{ManagePath}/{conferenceId}";

        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path + "/ticket-types", other.Token), HttpStatusCode.NotFound, "NotFound");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Post, path + "/ticket-types", other.Token, TicketBody("Vé B")), HttpStatusCode.NotFound, "NotFound");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Put, $"{path}/ticket-types/{ticketTypeId}", other.Token, TicketBody("Vé B")), HttpStatusCode.NotFound, "NotFound");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Delete, $"{path}/ticket-types/{ticketTypeId}", other.Token), HttpStatusCode.NotFound, "NotFound");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Post, path + "/registration/open", other.Token, new { registrationCloseAt = OpenDeadline }), HttpStatusCode.NotFound, "NotFound");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Post, path + "/registration/close", other.Token), HttpStatusCode.NotFound, "NotFound");
    }

    // ---------- LOẠI VÉ (BR43, BR44) ----------

    // Thêm, trùng tên (khác hoa thường), sửa, Id của hội nghị khác, xóa.
    [Fact]
    public async Task TicketTypeCrudFollowsRules()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var otherConferenceId = await _api.CreateConferenceAsync(owner.Token);
        var path = $"{ManagePath}/{conferenceId}/ticket-types";

        var ticketTypeId = await _api.CreateTicketTypeAsync(owner.Token, conferenceId, "Vé thường", 300_000m, 250);
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Post, path, owner.Token, TicketBody("VÉ THƯỜNG")),
            HttpStatusCode.Conflict,
            "TicketTypeNameTaken");
        await AssertValidationCodeAsync(
            await _api.SendAsync(HttpMethod.Post, path, owner.Token, new { nameVi = "Vé lẻ", nameEn = "Odd", price = 1.5m, quota = 10 }),
            "PriceWhole");

        var update = new { nameVi = "Vé phổ thông", nameEn = "Standard ticket", price = 250_000m, quota = 300 };
        var updated = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Put, $"{path}/{ticketTypeId}", owner.Token, update));
        Assert.Equal(0, updated.GetProperty("promotedCount").GetInt32());
        var list = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, owner.Token));
        Assert.Equal(1, list.GetArrayLength());
        Assert.Equal("Vé phổ thông", list[0].GetProperty("nameVi").GetString());
        Assert.Equal(250_000m, list[0].GetProperty("price").GetDecimal());
        Assert.Equal(300, list[0].GetProperty("quota").GetInt32());
        Assert.Equal(0, list[0].GetProperty("heldCount").GetInt32());

        var otherPath = $"{ManagePath}/{otherConferenceId}/ticket-types/{ticketTypeId}";
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Put, otherPath, owner.Token, update), HttpStatusCode.NotFound, "NotFound");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Delete, otherPath, owner.Token), HttpStatusCode.NotFound, "NotFound");

        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, $"{path}/{ticketTypeId}", owner.Token));
        var empty = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, owner.Token));
        Assert.Equal(0, empty.GetArrayLength());
    }

    // Tối đa 10 loại vé mỗi hội nghị.
    [Fact]
    public async Task EleventhTicketTypeIsRejected()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        for (var i = 1; i <= 10; i++)
        {
            await _api.CreateTicketTypeAsync(owner.Token, conferenceId, $"Vé {i}", 0m, 10);
        }

        var response = await _api.SendAsync(HttpMethod.Post, $"{ManagePath}/{conferenceId}/ticket-types", owner.Token, TicketBody("Vé 11"));
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "TooManyTicketTypes");
    }

    // ---------- MỞ / ĐÓNG ĐĂNG KÝ (BR45, BR46) ----------

    // Thiếu vé, thiếu phiên, hạn sai → lỗi; mở, gia hạn, đóng ngay, đóng lần 2, mở lại.
    [Fact]
    public async Task RegistrationLifecycle()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var openPath = $"{ManagePath}/{conferenceId}/registration/open";
        var closePath = $"{ManagePath}/{conferenceId}/registration/close";

        await AssertProblemAsync(await OpenAsync(owner.Token, conferenceId, OpenDeadline), HttpStatusCode.UnprocessableEntity, "NoTicketTypes");
        await _api.CreateTicketTypeAsync(owner.Token, conferenceId, "Vé thường", 300_000m, 250);
        await AssertProblemAsync(await OpenAsync(owner.Token, conferenceId, OpenDeadline), HttpStatusCode.UnprocessableEntity, "NoSessions");
        await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody());

        await AssertProblemAsync(
            await OpenAsync(owner.Token, conferenceId, "2026-12-03T08:15:00+07:00"),
            HttpStatusCode.UnprocessableEntity,
            "RegistrationCloseAfterStart");
        await AssertProblemAsync(
            await OpenAsync(owner.Token, conferenceId, "2026-11-01T08:00:00+07:00"),
            HttpStatusCode.UnprocessableEntity,
            "RegistrationCloseInPast");

        var opened = await ReadOkJsonAsync(await OpenAsync(owner.Token, conferenceId, "2026-11-30T17:00:00+07:00"));
        Assert.Equal("RegistrationOpen", opened.GetProperty("status").GetString());

        var extended = await ReadOkJsonAsync(await OpenAsync(owner.Token, conferenceId, OpenDeadline));
        Assert.Equal("RegistrationOpen", extended.GetProperty("status").GetString());
        Assert.Equal(new DateTime(2026, 12, 1, 16, 59, 0, DateTimeKind.Utc), extended.GetProperty("registrationCloseAt").GetDateTime());

        var closed = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, closePath, owner.Token));
        Assert.Equal("RegistrationClosed", closed.GetProperty("status").GetString());
        Assert.Equal(new DateTime(2026, 11, 5, 3, 0, 0, DateTimeKind.Utc), closed.GetProperty("registrationCloseAt").GetDateTime());
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Post, closePath, owner.Token), HttpStatusCode.UnprocessableEntity, "InvalidConferenceStatus");

        var reopened = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, openPath, owner.Token, new { registrationCloseAt = OpenDeadline }));
        Assert.Equal("RegistrationOpen", reopened.GetProperty("status").GetString());
    }

    // Đã mở: không xóa hội nghị, không đổi hạn qua sửa thông tin, không xóa loại vé cuối; giữ nguyên hạn thì sửa được.
    [Fact]
    public async Task OpenConferenceIsProtected()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var ticketTypeId = await _api.CreateTicketTypeAsync(owner.Token, conferenceId, "Vé thường", 300_000m, 250);
        await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody());
        await ReadOkJsonAsync(await OpenAsync(owner.Token, conferenceId, OpenDeadline));
        var path = $"{ManagePath}/{conferenceId}";

        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Delete, path, owner.Token), HttpStatusCode.UnprocessableEntity, "ConferenceNotDraft");
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Delete, $"{path}/ticket-types/{ticketTypeId}", owner.Token),
            HttpStatusCode.UnprocessableEntity,
            "NoTicketTypes");
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Put, path, owner.Token, DetailsBody("2026-12-01T20:00:00+07:00")),
            HttpStatusCode.UnprocessableEntity,
            "RegistrationCloseLocked");
        AssertNoContent(await _api.SendAsync(HttpMethod.Put, path, owner.Token, DetailsBody(OpenDeadline)));

        // Sau "đóng ngay", gửi lại đúng hạn API trả về (đã làm tròn phút) vẫn sửa được thông tin khác.
        var closed = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, $"{path}/registration/close", owner.Token));
        var closedAt = closed.GetProperty("registrationCloseAt").GetString();
        Assert.NotNull(closedAt);
        AssertNoContent(await _api.SendAsync(HttpMethod.Put, path, owner.Token, DetailsBody(closedAt)));
    }

    // BR42: qua hạn thì danh sách / chi tiết của BTC và trang công khai đều trả "đã đóng" dù chưa có job ghi trạng thái.
    [Fact]
    public async Task OpenConferencePastDeadlineIsReportedClosed()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        await _api.CreateTicketTypeAsync(owner.Token, conferenceId, "Vé thường", 300_000m, 250);
        await _api.CreateSessionAsync(owner.Token, conferenceId, SessionBody());
        await ReadOkJsonAsync(await OpenAsync(owner.Token, conferenceId, OpenDeadline));

        _clock.Advance(TimeSpan.FromDays(27));

        var mine = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, ManagePath, owner.Token));
        Assert.Equal("RegistrationClosed", mine[0].GetProperty("status").GetString());
        var detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{ManagePath}/{conferenceId}", owner.Token));
        Assert.Equal("RegistrationClosed", detail.GetProperty("status").GetString());
        var publicDetail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"/api/conferences/{conferenceId}", null));
        Assert.Equal("RegistrationClosed", publicDetail.GetProperty("status").GetString());
    }

    // ---------- HELPER ----------
    private static object TicketBody(string nameVi)
    {
        return new { nameVi, nameEn = "Ticket", price = 100_000m, quota = 10 };
    }

    private static object SessionBody()
    {
        return new { titleVi = "AI trong nông nghiệp", titleEn = "AI in agriculture", durationMinutes = 60 };
    }

    private static object DetailsBody(string registrationCloseAt)
    {
        return new
        {
            nameVi = "Công nghệ Xanh 2026 (sửa)",
            nameEn = "Green Tech 2026",
            venue = "Hà Nội",
            registrationCloseAt,
            requireApproval = true
        };
    }

    private async Task<HttpResponseMessage> OpenAsync(string token, Guid conferenceId, string registrationCloseAt)
    {
        var path = $"{ManagePath}/{conferenceId}/registration/open";
        return await _api.SendAsync(HttpMethod.Post, path, token, new { registrationCloseAt });
    }
}
