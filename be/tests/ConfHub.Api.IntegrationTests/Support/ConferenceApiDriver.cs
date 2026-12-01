using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ConfHub.Application.Common.Security;
using ConfHub.Domain.Accounts;
using ConfHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ConfHub.Api.IntegrationTests.Support;

// Gọi API như client thật cho các test G3 (phiên, diễn giả): tạo tài khoản, đăng nhập, gửi request, đọc JSON / lỗi.
public sealed class ConferenceApiDriver(ConfHubApiFactory databaseFactory, HttpClient client)
{
    public const string ManagePath = "/api/manage/conferences";
    private const string Password = "matkhau123";

    public static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    public static async Task<Guid> ReadCreatedIdAsync(HttpResponseMessage response)
    {
        var body = await ReadJsonAsync(response);
        Assert.True(response.StatusCode == HttpStatusCode.Created, body.ToString());
        var id = body.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        return id;
    }

    public static async Task<JsonElement> ReadOkJsonAsync(HttpResponseMessage response)
    {
        var body = await ReadJsonAsync(response);
        Assert.True(response.StatusCode == HttpStatusCode.OK, body.ToString());
        return body;
    }

    public static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expectedStatus, string code)
    {
        var body = await ReadJsonAsync(response);
        Assert.True(response.StatusCode == expectedStatus, body.ToString());
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(code, body.GetProperty("code").GetString());
    }

    // Lỗi 400 của validator: mã lỗi nằm trong "errors" theo từng trường.
    public static async Task AssertValidationCodeAsync(HttpResponseMessage response, string errorCode)
    {
        var body = await ReadJsonAsync(response);
        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, body.ToString());
        var codes = new List<string>();
        foreach (var field in body.GetProperty("errors").EnumerateObject())
        {
            foreach (var code in field.Value.EnumerateArray())
            {
                codes.Add(code.GetString() ?? string.Empty);
            }
        }

        Assert.Contains(errorCode, codes);
    }

    public static void AssertNoContent(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token, object? body = null)
    {
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request);
    }

    // Tài khoản Active lấy quyền từ seed, đăng nhập qua endpoint thật.
    public async Task<TestAccount> CreateAccountAsync(string roleCode, string fullName = "Lan")
    {
        var email = $"speaking-{Guid.NewGuid():N}@test.local";
        Guid userId;
        await using (var scope = databaseFactory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
            var role = await dbContext.Set<Role>().SingleAsync(role => role.Code == roleCode);
            var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            var user = User.CreateActive(email, passwordHasher.Hash(Password), fullName, role, "Trường");
            dbContext.Set<User>().Add(user);
            await dbContext.SaveChangesAsync();
            userId = user.Id;
        }

        var response = await SendAsync(HttpMethod.Post, "/api/auth/login", null, new { email, password = Password });
        var body = await ReadOkJsonAsync(response);
        var accessToken = body.GetProperty("accessToken").GetString();
        Assert.NotNull(accessToken);
        return new TestAccount(userId, email, accessToken);
    }

    // Tài khoản chưa xác thực email (Unverified): không được mời làm diễn giả (BR32).
    public async Task<string> CreateUnverifiedEmailAsync()
    {
        var email = $"unverified-{Guid.NewGuid():N}@test.local";
        await using var scope = databaseFactory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        var role = await dbContext.Set<Role>().SingleAsync(role => role.Code == RoleCodes.Attendee);
        dbContext.Set<User>().Add(User.Register(email, "hash", "Chưa xác thực", role, null));
        await dbContext.SaveChangesAsync();
        return email;
    }

    // Hội nghị 03–04/12/2026, 08:00–17:00 (đồng hồ test cố định 05/11/2026).
    public async Task<Guid> CreateConferenceAsync(string token)
    {
        var body = new
        {
            nameVi = "Công nghệ Xanh 2026",
            nameEn = "Green Tech 2026",
            venue = "Hà Nội",
            startDate = "2026-12-03",
            endDate = "2026-12-04",
            dayStartTime = "08:00",
            dayEndTime = "17:00",
            registrationCloseAt = "2026-12-01T23:59:00+07:00",
            requireApproval = true
        };
        return await ReadCreatedIdAsync(await SendAsync(HttpMethod.Post, ManagePath, token, body));
    }

    public async Task<Guid> CreateSessionAsync(string token, Guid conferenceId, object body)
    {
        return await ReadCreatedIdAsync(await SendAsync(HttpMethod.Post, $"{ManagePath}/{conferenceId}/sessions", token, body));
    }

    public async Task<Guid> InviteAsync(string token, Guid conferenceId, Guid sessionId, string email)
    {
        var path = $"{ManagePath}/{conferenceId}/sessions/{sessionId}/speakers";
        return await ReadCreatedIdAsync(await SendAsync(HttpMethod.Post, path, token, new { email }));
    }

    public async Task RespondAsync(string token, Guid sessionId, string response)
    {
        var result = await SendAsync(HttpMethod.Put, $"/api/me/speaking/sessions/{sessionId}", token, new { response });
        await ReadOkJsonAsync(result);
    }

    public async Task<Guid> CreateTicketTypeAsync(string token, Guid conferenceId, string nameVi, decimal price, int quota)
    {
        var body = new { nameVi, nameEn = "Ticket", price, quota };
        var path = $"{ManagePath}/{conferenceId}/ticket-types";
        return await ReadCreatedIdAsync(await SendAsync(HttpMethod.Post, path, token, body));
    }

    public async Task OpenRegistrationAsync(string token, Guid conferenceId, string registrationCloseAt)
    {
        var path = $"{ManagePath}/{conferenceId}/registration/open";
        await ReadOkJsonAsync(await SendAsync(HttpMethod.Post, path, token, new { registrationCloseAt }));
    }

    // Id các ngày của hội nghị theo thứ tự ngày.
    public async Task<List<Guid>> GetDayIdsAsync(string token, Guid conferenceId)
    {
        var detail = await ReadOkJsonAsync(await SendAsync(HttpMethod.Get, $"{ManagePath}/{conferenceId}", token));
        var dayIds = new List<Guid>();
        foreach (var day in detail.GetProperty("days").EnumerateArray())
        {
            dayIds.Add(day.GetProperty("id").GetGuid());
        }

        return dayIds;
    }
}
