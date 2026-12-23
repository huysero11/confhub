using System.Net;
using System.Text.Json;
using ConfHub.Api.IntegrationTests.Support;
using ConfHub.Application.Common.Security;
using ConfHub.Domain.Accounts;
using ConfHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static ConfHub.Api.IntegrationTests.Support.ConferenceApiDriver;

namespace ConfHub.Api.IntegrationTests.Accounts;

// T6.1: quản trị viên quản lý tài khoản (UC20, BR86–BR89).
[Collection(ApiCollectionDefinition.Name)]
public sealed class AdminAccountApiTests : IDisposable
{
    private const string AccountsPath = "/api/admin/accounts";
    private const string Password = "matkhau123";

    private readonly ConfHubApiFactory _factory;
    private readonly HttpClient _client;
    private readonly ConferenceApiDriver _api;

    public AdminAccountApiTests(ConfHubApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        _api = new ConferenceApiDriver(factory, _client);
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    // ---------- PHÂN QUYỀN ----------
    [Fact]
    public async Task OnlyAdministratorsCanManageAccounts()
    {
        var organizer = await _api.CreateAccountAsync(RoleCodes.Organizer);

        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Get, AccountsPath, null), HttpStatusCode.Unauthorized, "Unauthorized");
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Get, AccountsPath, organizer.Token), HttpStatusCode.Forbidden, "Forbidden");
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Post, $"{AccountsPath}/{organizer.Id}/lock", organizer.Token),
            HttpStatusCode.Forbidden,
            "Forbidden");
    }

    // ---------- DANH SÁCH (BR89) ----------
    [Fact]
    public async Task ListFiltersByStatusRoleAndText()
    {
        var admin = await _api.CreateAccountAsync(RoleCodes.Admin);
        var marker = Guid.NewGuid().ToString("N");
        var pendingId = await CreatePendingAsync(RoleCodes.Supplier, $"Nhà hàng {marker}");
        var organizerId = await CreatePendingAsync(RoleCodes.Organizer, $"Viện {marker}");
        await ApproveAsync(admin, organizerId);

        // Tìm theo đơn vị thấy cả hai, không lọc trạng thái.
        var all = await GetListAsync(admin, $"?q={marker}");
        Assert.Equal(2, all.GetProperty("total").GetInt32());

        var pending = await GetListAsync(admin, $"?q={marker}&status=PendingApproval");
        var item = Assert.Single(pending.GetProperty("items").EnumerateArray().ToList());
        Assert.Equal(pendingId, item.GetProperty("id").GetGuid());
        Assert.Equal(RoleCodes.Supplier, item.GetProperty("role").GetString());
        Assert.Equal("PendingApproval", item.GetProperty("status").GetString());
        Assert.False(item.TryGetProperty("passwordHash", out _));
        Assert.True(pending.GetProperty("pendingCount").GetInt32() >= 1);

        var organizers = await GetListAsync(admin, $"?q={marker}&role=Organizer");
        Assert.Equal(1, organizers.GetProperty("total").GetInt32());

        await AssertValidationCodeAsync(
            await _api.SendAsync(HttpMethod.Get, $"{AccountsPath}?status=Pending", admin.Token), "InvalidStatus");
    }

    // ---------- DUYỆT, TỪ CHỐI (BR86) ----------
    // Duyệt → đăng nhập được, có email; duyệt lại → 422.
    [Fact]
    public async Task ApprovedAccountCanSignInAndGetsEmail()
    {
        var admin = await _api.CreateAccountAsync(RoleCodes.Admin);
        var userId = await CreatePendingAsync(RoleCodes.Organizer, "Viện Môi trường");
        var email = await GetEmailAsync(userId);
        await AssertProblemAsync(await LoginAsync(email), HttpStatusCode.Forbidden, AccountErrorCodes.AccountPending);

        await ApproveAsync(admin, userId);

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email)).StatusCode);
        var sent = Assert.Single(await _factory.EmailSender.WaitForAsync(email, FakeEmailSender.AccountReviewResultKind));
        Assert.Equal("Approved", sent.Token);
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Post, $"{AccountsPath}/{userId}/approve", admin.Token),
            HttpStatusCode.UnprocessableEntity,
            AccountErrorCodes.InvalidAccountStatus);
    }

    // Từ chối cần lý do; lý do vào email; tài khoản thành Locked.
    [Fact]
    public async Task RejectedAccountIsLockedAndReasonIsEmailed()
    {
        var admin = await _api.CreateAccountAsync(RoleCodes.Admin);
        var userId = await CreatePendingAsync(RoleCodes.Supplier, "Hoa tươi");
        var email = await GetEmailAsync(userId);
        var path = $"{AccountsPath}/{userId}/reject";
        await AssertValidationCodeAsync(
            await _api.SendAsync(HttpMethod.Post, path, admin.Token, new { reason = " " }), "ReasonLength");

        AssertNoContent(await _api.SendAsync(HttpMethod.Post, path, admin.Token, new { reason = "Thiếu giấy phép" }));

        await AssertProblemAsync(await LoginAsync(email), HttpStatusCode.Forbidden, AccountErrorCodes.AccountLocked);
        var sent = Assert.Single(await _factory.EmailSender.WaitForAsync(email, FakeEmailSender.AccountReviewResultKind));
        Assert.Equal("Rejected:Thiếu giấy phép", sent.Token);
    }

    // ---------- KHÓA, MỞ KHÓA (BR87) ----------
    // Khóa → phiên đang có không làm mới được, không đăng nhập được; mở → đăng nhập lại được.
    [Fact]
    public async Task LockRevokesSessionsAndUnlockRestoresAccess()
    {
        var admin = await _api.CreateAccountAsync(RoleCodes.Admin);
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var refreshToken = RefreshCookie.ReadValue(await LoginAsync(attendee.Email));

        AssertNoContent(await _api.SendAsync(HttpMethod.Post, $"{AccountsPath}/{attendee.Id}/lock", admin.Token));

        Assert.Equal(0, await CountActiveRefreshTokensAsync(attendee.Id));
        using (var refreshRequest = RefreshCookie.Post("/api/auth/refresh", refreshToken))
        {
            await AssertProblemAsync(
                await _client.SendAsync(refreshRequest), HttpStatusCode.Unauthorized, AccountErrorCodes.SessionExpired);
        }

        await AssertProblemAsync(await LoginAsync(attendee.Email), HttpStatusCode.Forbidden, AccountErrorCodes.AccountLocked);

        AssertNoContent(await _api.SendAsync(HttpMethod.Post, $"{AccountsPath}/{attendee.Id}/unlock", admin.Token));
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(attendee.Email)).StatusCode);
    }

    [Fact]
    public async Task AdministratorCannotLockSelfOrUnknownAccount()
    {
        var admin = await _api.CreateAccountAsync(RoleCodes.Admin);

        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Post, $"{AccountsPath}/{admin.Id}/lock", admin.Token),
            HttpStatusCode.UnprocessableEntity,
            AccountErrorCodes.CannotLockSelf);
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Post, $"{AccountsPath}/{Guid.NewGuid()}/lock", admin.Token),
            HttpStatusCode.NotFound,
            "NotFound");
    }

    // ---------- TẠO TÀI KHOẢN (BR88) ----------
    // Tạo nhân viên → email có link; đặt mật khẩu bằng link đó rồi đăng nhập được.
    [Fact]
    public async Task CreatedStaffSetsPasswordFromEmailThenSignsIn()
    {
        var admin = await _api.CreateAccountAsync(RoleCodes.Admin);
        var email = $"staff-{Guid.NewGuid():N}@test.local";
        var body = new { fullName = "Đỗ Nam", email, role = RoleCodes.Staff };

        await ReadCreatedIdAsync(await _api.SendAsync(HttpMethod.Post, AccountsPath, admin.Token, body));

        var sent = Assert.Single(await _factory.EmailSender.WaitForAsync(email, FakeEmailSender.AccountCreatedKind));
        AssertNoContent(await _api.SendAsync(
            HttpMethod.Post, "/api/auth/reset-password", null, new { token = sent.Token, newPassword = Password }));
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email)).StatusCode);

        // Email đã có → 409; vai trò tự đăng ký được → 400.
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Post, AccountsPath, admin.Token, body),
            HttpStatusCode.Conflict,
            AccountErrorCodes.EmailTaken);
        await AssertValidationCodeAsync(
            await _api.SendAsync(
                HttpMethod.Post, AccountsPath, admin.Token, new { fullName = "Lan", email = "x@test.local", role = RoleCodes.Organizer }),
            AccountErrorCodes.RoleNotAllowed);
    }

    // ---------- HELPER ----------
    private Task<HttpResponseMessage> LoginAsync(string email)
    {
        return _api.SendAsync(HttpMethod.Post, "/api/auth/login", null, new { email, password = Password });
    }

    private async Task ApproveAsync(TestAccount admin, Guid userId)
    {
        AssertNoContent(await _api.SendAsync(HttpMethod.Post, $"{AccountsPath}/{userId}/approve", admin.Token));
    }

    private async Task<JsonElement> GetListAsync(TestAccount admin, string queryString)
    {
        return await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, AccountsPath + queryString, admin.Token));
    }

    // Tài khoản đã xác thực email, đang chờ duyệt (tạo thẳng trong CSDL, không qua email xác thực).
    private async Task<Guid> CreatePendingAsync(string roleCode, string organization)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var role = await dbContext.Set<Role>().SingleAsync(role => role.Code == roleCode);
        var user = User.Register(
            $"pending-{Guid.NewGuid():N}@test.local", passwordHasher.Hash(Password), "Mai Lan", role, organization);
        user.VerifyEmail();
        dbContext.Set<User>().Add(user);
        await dbContext.SaveChangesAsync();
        return user.Id;
    }

    private async Task<string> GetEmailAsync(Guid userId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        return await dbContext.Set<User>().Where(user => user.Id == userId).Select(user => user.Email).SingleAsync();
    }

    private async Task<int> CountActiveRefreshTokensAsync(Guid userId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        return await dbContext.Set<UserToken>()
            .CountAsync(token => token.UserId == userId && token.Purpose == TokenPurpose.Refresh && token.UsedAt == null);
    }
}
