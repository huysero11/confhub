using System.Net;
using System.Text.Json;
using ConfHub.Api.IntegrationTests.Support;
using ConfHub.Application.Common.Time;
using ConfHub.Domain.Accounts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using static ConfHub.Api.IntegrationTests.Support.ConferenceApiDriver;

namespace ConfHub.Api.IntegrationTests.ServiceItems;

// T6.2: danh mục (UC21), suất trong khung nghỉ (UC24), chọn suất + voucher (UC22), yêu cầu thiết bị (UC23, UC24).
[Collection(ApiCollectionDefinition.Name)]
public sealed class ServiceApiTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _webFactory;
    private readonly HttpClient _client;
    private readonly ConferenceApiDriver _api;

    // Giờ nghiệp vụ cố định 05/11/2026 như RegistrationApiTests.
    public ServiceApiTests(ConfHubApiFactory factory)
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

    // ---------- DANH MỤC (UC21) ----------
    [Fact]
    public async Task CatalogIsManagedByOwnerOnly()
    {
        var setup = await CreateSetupAsync();
        var itemsPath = $"{setup.Path}/service-items";
        var otherOwner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Get, itemsPath, setup.Supplier.Token), HttpStatusCode.Forbidden, "Forbidden");
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Get, itemsPath, otherOwner.Token), HttpStatusCode.NotFound, "NotFound");

        var suppliers = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{setup.Path}/suppliers", setup.Owner.Token));
        Assert.Contains(suppliers.EnumerateArray().ToList(), supplier => supplier.GetProperty("id").GetGuid() == setup.Supplier.Id);

        // Trùng tên → 409; nhà cung cấp là tài khoản vai trò khác → 400.
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Post, itemsPath, setup.Owner.Token, ItemBody("Rental", "Micro", setup.Supplier.Id)),
            HttpStatusCode.Conflict,
            "ServiceItemNameTaken");
        await AssertValidationCodeAsync(
            await _api.SendAsync(HttpMethod.Post, itemsPath, setup.Owner.Token, ItemBody("Rental", "Loa", setup.Owner.Id)),
            "SupplierNotFound");

        // Sửa giá, đọc lại thấy giá mới; loại không đổi.
        var update = new { nameVi = "Micro không dây", nameEn = "Wireless mic", unitPrice = 150000, quantityPerRoom = 3, availableQuantity = 1, supplierId = setup.Supplier.Id };
        AssertNoContent(await _api.SendAsync(HttpMethod.Put, $"{itemsPath}/{setup.MicrophoneId}", setup.Owner.Token, update));
        var items = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, itemsPath, setup.Owner.Token));
        var microphone = FindById(items, setup.MicrophoneId);
        Assert.Equal("Rental", microphone.GetProperty("kind").GetString());
        Assert.Equal(150000m, microphone.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(1, microphone.GetProperty("availableQuantity").GetInt32());
        Assert.Equal("Trường", microphone.GetProperty("supplierName").GetString());
    }

    // Mặt hàng đang phục vụ trong khung nghỉ không xóa được; gỡ suất xong thì xóa được.
    [Fact]
    public async Task ItemInUseCannotBeDeleted()
    {
        var setup = await CreateSetupAsync();
        await SetServiceAsync(setup, setup.LunchBreakId, setup.LunchId, isServiceOptional: true);
        var lunchPath = $"{setup.Path}/service-items/{setup.LunchId}";
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Delete, lunchPath, setup.Owner.Token), HttpStatusCode.Conflict, "ServiceItemInUse");

        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, ServicePath(setup, setup.LunchBreakId), setup.Owner.Token));
        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, lunchPath, setup.Owner.Token));
    }

    // Khung nghỉ không nhận hàng cho thuê (422) và mặt hàng của hội nghị khác (400).
    [Fact]
    public async Task BreakServiceNeedsConsumableOfSameConference()
    {
        var setup = await CreateSetupAsync();
        var otherSetup = await CreateSetupAsync();
        var path = ServicePath(setup, setup.LunchBreakId);

        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Put, path, setup.Owner.Token, new { serviceItemId = setup.MicrophoneId, isServiceOptional = false }),
            HttpStatusCode.UnprocessableEntity,
            "ServiceItemKindMismatch");
        await AssertValidationCodeAsync(
            await _api.SendAsync(HttpMethod.Put, path, setup.Owner.Token, new { serviceItemId = otherSetup.LunchId, isServiceOptional = false }),
            "ServiceItemNotInConference");
    }

    // ---------- CHỌN SUẤT, VOUCHER (UC22) ----------

    // Trang công khai liệt kê suất; đăng ký kèm suất tự chọn; duyệt xong có thêm voucher bữa trưa.
    [Fact]
    public async Task ApprovedAttendeeGetsIncludedAndChosenVouchers()
    {
        var setup = await CreateSetupAsync();
        await SetServiceAsync(setup, setup.LunchBreakId, setup.LunchId, isServiceOptional: false);
        await SetServiceAsync(setup, setup.DinnerBreakId, setup.DinnerId, isServiceOptional: true);
        var ticketTypeId = await OpenAsync(setup);
        var publicDetail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"/api/conferences/{setup.ConferenceId}", null));
        var meals = publicDetail.GetProperty("meals");
        Assert.Equal(2, meals.GetArrayLength());
        Assert.False(meals[0].GetProperty("isServiceOptional").GetBoolean());
        Assert.False(meals[0].TryGetProperty("unitPrice", out _));
        var attendee = await _api.CreateAccountAsync(RoleCodes.Attendee);

        // Bữa trưa đã gồm trong vé nên không nằm trong danh sách được chọn.
        await AssertValidationCodeAsync(await RegisterAsync(attendee, setup, ticketTypeId, setup.LunchBreakId), "BreakNotSelectable");
        Assert.Equal(HttpStatusCode.Created, (await RegisterAsync(attendee, setup, ticketTypeId, setup.DinnerBreakId)).StatusCode);
        Assert.Equal(0, await ReadVoucherCountAsync(setup, setup.LunchBreakId));
        Assert.Equal(1, await ReadVoucherCountAsync(setup, setup.DinnerBreakId));

        await ApproveAllAsync(setup);

        Assert.Equal(1, await WaitForVoucherCountAsync(setup, setup.LunchBreakId, 1));
        var mine = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, MyPath(setup), attendee.Token));
        Assert.Equal(2, mine.GetProperty("meals").GetArrayLength());
        Assert.Equal(setup.DinnerBreakId, Assert.Single(mine.GetProperty("selectedBreakIds").EnumerateArray().ToList()).GetGuid());

        // Bỏ tiệc tối: voucher bữa trưa không bị ảnh hưởng.
        AssertNoContent(await _api.SendAsync(HttpMethod.Put, $"{MyPath(setup)}/meals", attendee.Token, new { breakIds = Array.Empty<Guid>() }));
        Assert.Equal(1, await ReadVoucherCountAsync(setup, setup.LunchBreakId));
        Assert.Equal(0, await ReadVoucherCountAsync(setup, setup.DinnerBreakId));
    }

    // BR94: đổi sang gồm trong vé → cấp bù cho người đã duyệt; gỡ suất → mất voucher; đăng ký không gửi suất vẫn được.
    [Fact]
    public async Task ChangingBreakServiceUpdatesVouchers()
    {
        var setup = await CreateSetupAsync();
        await SetServiceAsync(setup, setup.LunchBreakId, setup.LunchId, isServiceOptional: true);
        var ticketTypeId = await OpenAsync(setup);
        var approved = await _api.CreateAccountAsync(RoleCodes.Attendee);
        var pending = await _api.CreateAccountAsync(RoleCodes.Attendee);
        Assert.Equal(HttpStatusCode.Created, (await RegisterAsync(approved, setup, ticketTypeId)).StatusCode);
        await ApproveAllAsync(setup);
        Assert.Equal(HttpStatusCode.Created, (await RegisterAsync(pending, setup, ticketTypeId)).StatusCode);
        Assert.Equal(0, await ReadVoucherCountAsync(setup, setup.LunchBreakId));

        await SetServiceAsync(setup, setup.LunchBreakId, setup.LunchId, isServiceOptional: false);
        Assert.Equal(1, await WaitForVoucherCountAsync(setup, setup.LunchBreakId, 1));

        AssertNoContent(await _api.SendAsync(HttpMethod.Delete, ServicePath(setup, setup.LunchBreakId), setup.Owner.Token));
        Assert.Equal(0, await ReadVoucherCountAsync(setup, setup.LunchBreakId));
    }

    // ---------- THIẾT BỊ (UC23, UC24) ----------
    [Fact]
    public async Task SpeakerRequestsEquipmentAndOrganizerReviews()
    {
        var setup = await CreateSetupAsync();
        var sessionId = await _api.CreateSessionAsync(setup.Owner.Token, setup.ConferenceId, new { titleVi = "Tọa đàm", titleEn = "Panel", durationMinutes = 60 });
        var speaker = await _api.CreateAccountAsync(RoleCodes.Attendee, "Long");
        await _api.InviteAsync(setup.Owner.Token, setup.ConferenceId, sessionId, speaker.Email);
        var path = $"/api/me/speaking/sessions/{sessionId}/equipment";

        // Chưa nhận lời → 404 như phiên không tồn tại.
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Get, path, speaker.Token), HttpStatusCode.NotFound, "NotFound");
        await _api.RespondAsync(speaker.Token, sessionId, "Accepted");

        var body = new { serviceItemId = setup.MicrophoneId, quantity = 2 };
        var requestId = await ReadCreatedIdAsync(await _api.SendAsync(HttpMethod.Post, path, speaker.Token, body));
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Post, path, speaker.Token, body), HttpStatusCode.Conflict, "EquipmentAlreadyRequested");
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Post, path, speaker.Token, new { serviceItemId = setup.LunchId, quantity = 1 }),
            HttpStatusCode.UnprocessableEntity,
            "ServiceItemKindMismatch");
        AssertNoContent(await _api.SendAsync(HttpMethod.Put, $"{path}/{requestId}", speaker.Token, new { quantity = 3 }));

        var managePath = $"{setup.Path}/equipment-requests";
        var row = Assert.Single((await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, managePath, setup.Owner.Token))).EnumerateArray().ToList());
        Assert.Equal("Pending", row.GetProperty("status").GetString());
        Assert.Equal(3, row.GetProperty("quantity").GetInt32());
        Assert.Equal("Long", row.GetProperty("speakerNames")[0].GetString());
        Assert.Equal(1, await ReadPendingCountAsync(setup, "pendingEquipmentRequestCount"));

        AssertNoContent(await _api.SendAsync(
            HttpMethod.Put, $"{managePath}/{requestId}/review", setup.Owner.Token, new { isApproved = true, quantity = 1 }));
        Assert.Equal(0, await ReadPendingCountAsync(setup, "pendingEquipmentRequestCount"));

        // Đã xử lý thì diễn giả không sửa, không rút được nữa.
        await AssertProblemAsync(
            await _api.SendAsync(HttpMethod.Delete, $"{path}/{requestId}", speaker.Token),
            HttpStatusCode.UnprocessableEntity,
            "RequestAlreadyReviewed");
        var mine = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, path, speaker.Token));
        Assert.Equal("Approved", mine.GetProperty("requests")[0].GetProperty("status").GetString());
        Assert.Equal(1, mine.GetProperty("requests")[0].GetProperty("quantity").GetInt32());
        Assert.Equal(2, Assert.Single(mine.GetProperty("items").EnumerateArray().ToList()).GetProperty("quantityPerRoom").GetInt32());
    }

    // BTC tự thêm → duyệt luôn; BTC khác không duyệt được yêu cầu của hội nghị này; rút khi còn chờ.
    [Fact]
    public async Task OrganizerAddsEquipmentToOwnSessionsOnly()
    {
        var setup = await CreateSetupAsync();
        var otherSetup = await CreateSetupAsync();
        var sessionId = await _api.CreateSessionAsync(setup.Owner.Token, setup.ConferenceId, new { titleVi = "A", titleEn = "A", durationMinutes = 60 });
        var body = new { sessionId, serviceItemId = setup.MicrophoneId, quantity = 2 };
        var requestId = await ReadCreatedIdAsync(await _api.SendAsync(HttpMethod.Post, $"{setup.Path}/equipment-requests", setup.Owner.Token, body));
        var rows = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{setup.Path}/equipment-requests", setup.Owner.Token));
        Assert.Equal("Approved", rows[0].GetProperty("status").GetString());

        await AssertProblemAsync(
            await _api.SendAsync(
                HttpMethod.Put, $"{otherSetup.Path}/equipment-requests/{requestId}/review", otherSetup.Owner.Token, new { isApproved = false }),
            HttpStatusCode.NotFound,
            "NotFound");
        AssertNoContent(await _api.SendAsync(
            HttpMethod.Put, $"{setup.Path}/equipment-requests/{requestId}/review", setup.Owner.Token, new { isApproved = false }));
        rows = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{setup.Path}/equipment-requests", setup.Owner.Token));
        Assert.Equal("Rejected", rows[0].GetProperty("status").GetString());
        Assert.Equal(2, rows[0].GetProperty("quantity").GetInt32());
    }

    // ---------- HELPER ----------
    private static object ItemBody(string kind, string nameVi, Guid supplierId, int? quantityPerRoom = null)
    {
        return new { kind, nameVi, nameEn = nameVi, unitPrice = 100000, quantityPerRoom, availableQuantity = (int?)null, supplierId };
    }

    private static JsonElement FindById(JsonElement array, Guid id)
    {
        return array.EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == id);
    }

    private static string ServicePath(ServiceSetup setup, Guid breakId)
    {
        return $"{setup.Path}/days/{setup.DayId}/breaks/{breakId}/service";
    }

    private static string MyPath(ServiceSetup setup)
    {
        return $"/api/me/registrations/{setup.ConferenceId}";
    }

    private async Task SetServiceAsync(ServiceSetup setup, Guid breakId, Guid serviceItemId, bool isServiceOptional)
    {
        AssertNoContent(await _api.SendAsync(
            HttpMethod.Put, ServicePath(setup, breakId), setup.Owner.Token, new { serviceItemId, isServiceOptional }));
    }

    private async Task<HttpResponseMessage> RegisterAsync(TestAccount attendee, ServiceSetup setup, Guid ticketTypeId, params Guid[] optionalBreakIds)
    {
        var path = $"/api/conferences/{setup.ConferenceId}/registrations";
        if (optionalBreakIds.Length == 0)
        {
            return await _api.SendAsync(HttpMethod.Post, path, attendee.Token, new { ticketTypeId, dietType = "Regular" });
        }

        return await _api.SendAsync(HttpMethod.Post, path, attendee.Token, new { ticketTypeId, dietType = "Regular", optionalBreakIds });
    }

    private async Task ApproveAllAsync(ServiceSetup setup)
    {
        var page = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, $"{setup.Path}/registrations?status=Pending", setup.Owner.Token));
        var registrationIds = new List<Guid>();
        foreach (var item in page.GetProperty("items").EnumerateArray())
        {
            registrationIds.Add(item.GetProperty("id").GetGuid());
        }

        await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Post, $"{setup.Path}/registrations/approve", setup.Owner.Token, new { registrationIds }));
    }

    // Số việc chờ xử lý trên thẻ hội nghị ở "Hội nghị của tôi".
    private async Task<int> ReadPendingCountAsync(ServiceSetup setup, string propertyName)
    {
        var conferences = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, ManagePath, setup.Owner.Token));
        return FindById(conferences, setup.ConferenceId).GetProperty(propertyName).GetInt32();
    }

    // Số voucher của một khung nghỉ như BTC thấy ở trang quản lý.
    private async Task<int> ReadVoucherCountAsync(ServiceSetup setup, Guid breakId)
    {
        var detail = await ReadOkJsonAsync(await _api.SendAsync(HttpMethod.Get, setup.Path, setup.Owner.Token));
        return FindById(detail.GetProperty("days")[0].GetProperty("breaks"), breakId).GetProperty("voucherCount").GetInt32();
    }

    // Voucher gồm trong vé do consumer cấp ở nền → chờ tối đa 10 giây.
    private async Task<int> WaitForVoucherCountAsync(ServiceSetup setup, Guid breakId, int expectedCount)
    {
        var stopAt = DateTime.UtcNow.AddSeconds(10);
        var voucherCount = await ReadVoucherCountAsync(setup, breakId);
        while (voucherCount != expectedCount && DateTime.UtcNow < stopAt)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100));
            voucherCount = await ReadVoucherCountAsync(setup, breakId);
        }

        return voucherCount;
    }

    private async Task<Guid> OpenAsync(ServiceSetup setup)
    {
        await _api.CreateSessionAsync(setup.Owner.Token, setup.ConferenceId, new { titleVi = "Phiên", titleEn = "Session", durationMinutes = 60 });
        var ticketTypeId = await _api.CreateTicketTypeAsync(setup.Owner.Token, setup.ConferenceId, "Vé thường", 0m, 10);
        await _api.OpenRegistrationAsync(setup.Owner.Token, setup.ConferenceId, "2026-12-01T23:59:00+07:00");
        return ticketTypeId;
    }

    // Hội nghị nháp: ngày đầu có nghỉ trưa + nghỉ chiều; danh mục có suất trưa, tiệc, micro (2 mỗi phòng).
    private async Task<ServiceSetup> CreateSetupAsync()
    {
        var owner = await _api.CreateAccountAsync(RoleCodes.Organizer);
        var supplier = await _api.CreateAccountAsync(RoleCodes.Supplier);
        var conferenceId = await _api.CreateConferenceAsync(owner.Token);
        var path = $"{ManagePath}/{conferenceId}";
        var dayId = (await _api.GetDayIdsAsync(owner.Token, conferenceId))[0];
        var lunchBreakId = await ReadCreatedIdAsync(await _api.SendAsync(
            HttpMethod.Post, $"{path}/days/{dayId}/breaks", owner.Token, new { name = "Nghỉ trưa", startTime = "12:00", endTime = "13:00" }));
        var dinnerBreakId = await ReadCreatedIdAsync(await _api.SendAsync(
            HttpMethod.Post, $"{path}/days/{dayId}/breaks", owner.Token, new { name = "Nghỉ chiều", startTime = "16:00", endTime = "17:00" }));
        var lunchId = await ReadCreatedIdAsync(await _api.SendAsync(
            HttpMethod.Post, $"{path}/service-items", owner.Token, ItemBody("Consumable", "Suất trưa", supplier.Id)));
        var dinnerId = await ReadCreatedIdAsync(await _api.SendAsync(
            HttpMethod.Post, $"{path}/service-items", owner.Token, ItemBody("Consumable", "Tiệc", supplier.Id)));
        var microphoneId = await ReadCreatedIdAsync(await _api.SendAsync(
            HttpMethod.Post, $"{path}/service-items", owner.Token, ItemBody("Rental", "Micro", supplier.Id, 2)));

        return new ServiceSetup(owner, supplier, conferenceId, path, dayId, lunchBreakId, dinnerBreakId, lunchId, dinnerId, microphoneId);
    }

    private sealed record ServiceSetup(
        TestAccount Owner,
        TestAccount Supplier,
        Guid ConferenceId,
        string Path,
        Guid DayId,
        Guid LunchBreakId,
        Guid DinnerBreakId,
        Guid LunchId,
        Guid DinnerId,
        Guid MicrophoneId);
}
