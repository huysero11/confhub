using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Equipment;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.ServiceItems;
using ConfHub.Domain.Sessions;
using ConfHub.Infrastructure.IntegrationTests.Messaging;
using ConfHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ConfHub.Infrastructure.IntegrationTests.Persistence;

// T6.2: danh mục, voucher, yêu cầu thiết bị trên SQL Server thật (khóa ngoại, unique, xóa theo).
[Collection(DatabaseCollectionDefinition.Name)]
public class ServicePersistenceTests(OutboxFixture fixture)
{
    // Xóa khung nghỉ → CSDL xóa voucher của khung đó, đăng ký vẫn còn.
    [Fact]
    public async Task DeletingBreakDeletesItsVouchers()
    {
        var setup = await CreateSetupAsync();
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var registrations = scope.ServiceProvider.GetRequiredService<IRepository<Registration>>();
            var registration = NewRegistration(setup);
            registration.GrantVoucher(setup.BreakId);
            await registrations.AddAsync(registration);
        }

        Assert.Equal(1, await CountVouchersAsync(setup.BreakId));

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
            await dbContext.Set<BreakSlot>().Where(breakSlot => breakSlot.Id == setup.BreakId).ExecuteDeleteAsync();
        }

        Assert.Equal(0, await CountVouchersAsync(setup.BreakId));
    }

    // Hai nơi cùng cấp một voucher → nơi lưu sau bị unique index chặn; đọc lại thì thấy đã có.
    [Fact]
    public async Task SameVoucherCannotBeGrantedTwice()
    {
        var setup = await CreateSetupAsync();
        Guid registrationId;
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var registration = NewRegistration(setup);
            await scope.ServiceProvider.GetRequiredService<IRepository<Registration>>().AddAsync(registration);
            registrationId = registration.Id;
        }

        await using var firstScope = fixture.Services.CreateAsyncScope();
        await using var secondScope = fixture.Services.CreateAsyncScope();
        var firstRegistrations = firstScope.ServiceProvider.GetRequiredService<IRepository<Registration>>();
        var secondRegistrations = secondScope.ServiceProvider.GetRequiredService<IRepository<Registration>>();
        var firstCopy = await firstRegistrations.FirstOrDefaultAsync(new RegistrationWithVouchersByIdSpec(registrationId));
        var secondCopy = await secondRegistrations.FirstOrDefaultAsync(new RegistrationWithVouchersByIdSpec(registrationId));
        Assert.NotNull(firstCopy);
        Assert.NotNull(secondCopy);
        firstCopy.GrantVoucher(setup.BreakId);
        secondCopy.GrantVoucher(setup.BreakId);

        await firstRegistrations.SaveChangesAsync();
        var exception = await Assert.ThrowsAsync<ConflictException>(() => secondRegistrations.SaveChangesAsync());

        Assert.Equal("Duplicate", exception.Code);
        Assert.Equal(1, await CountVouchersAsync(setup.BreakId));
    }

    // Hội nghị nháp có đủ danh mục, suất trong khung nghỉ, yêu cầu thiết bị vẫn xóa được (khóa ngoại NO ACTION không chặn).
    [Fact]
    public async Task DraftConferenceWithServicesCanBeDeleted()
    {
        var setup = await CreateSetupAsync();

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var conferences = scope.ServiceProvider.GetRequiredService<IRepository<Conference>>();
            var conference = await conferences.GetByIdAsync(setup.ConferenceId);
            Assert.NotNull(conference);
            await conferences.DeleteAsync(conference);
        }

        await using var checkScope = fixture.Services.CreateAsyncScope();
        var dbContext = checkScope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        Assert.False(await dbContext.Set<ServiceItem>().AnyAsync(serviceItem => serviceItem.ConferenceId == setup.ConferenceId));
        Assert.False(await dbContext.Set<SessionEquipmentRequest>()
            .AnyAsync(equipmentRequest => equipmentRequest.SessionId == setup.SessionId));
    }

    // ---------- HELPER ----------
    private static Registration NewRegistration(ServiceSetup setup)
    {
        return Registration.Create(
            setup.ConferenceId,
            setup.AttendeeId,
            setup.TicketTypeId,
            DietType.Regular,
            Allergies.None,
            [],
            seatHeld: false,
            requireApproval: true);
    }

    private async Task<int> CountVouchersAsync(Guid breakId)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        return await dbContext.Set<Voucher>().CountAsync(voucher => voucher.BreakSlotId == breakId);
    }

    private async Task<Guid> CreateUserAsync(string roleCode)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        var role = await dbContext.Set<Role>().SingleAsync(role => role.Code == roleCode);
        var user = User.CreateActive($"service-{Guid.NewGuid():N}@test.local", "hash", "Minh", role, "Sen Vàng");
        await scope.ServiceProvider.GetRequiredService<IRepository<User>>().AddAsync(user);
        return user.Id;
    }

    // Hội nghị nháp: suất trưa gắn vào khung nghỉ (tự chọn → không phát sự kiện), micro có phiên yêu cầu.
    private async Task<ServiceSetup> CreateSetupAsync()
    {
        var ownerId = await CreateUserAsync(RoleCodes.Organizer);
        var supplierId = await CreateUserAsync(RoleCodes.Supplier);
        var attendeeId = await CreateUserAsync(RoleCodes.Attendee);

        await using var scope = fixture.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var details = new ConferenceDetails(
            "Hội nghị",
            "Conference",
            null,
            null,
            "Hà Nội",
            new DateTime(2026, 12, 1, 16, 59, 0, DateTimeKind.Utc),
            true);
        var conference = Conference.Create(
            ownerId,
            details,
            new DateOnly(2026, 12, 3),
            new DateOnly(2026, 12, 4),
            TimeRange.Create(new TimeOnly(8, 0), new TimeOnly(17, 0)),
            new DateOnly(2026, 11, 5),
            new DateTime(2026, 11, 5, 3, 0, 0, DateTimeKind.Utc),
            TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"));
        var dayId = conference.Days.First().Id;
        var breakSlot = conference.AddBreak(dayId, "Nghỉ trưa", TimeRange.Create(new TimeOnly(12, 0), new TimeOnly(13, 0)));
        var conferences = services.GetRequiredService<IRepository<Conference>>();
        await conferences.AddAsync(conference);

        var serviceItems = services.GetRequiredService<IRepository<ServiceItem>>();
        var lunch = ServiceItem.Create(
            conference.Id, ServiceItemKind.Consumable, new ServiceItemDetails("Suất trưa", "Lunch", 80_000m, null, null, supplierId));
        var microphone = ServiceItem.Create(
            conference.Id, ServiceItemKind.Rental, new ServiceItemDetails("Micro", "Microphone", 100_000m, 2, 0, supplierId));
        await serviceItems.AddAsync(lunch);
        await serviceItems.AddAsync(microphone);
        conference.SetBreakService(dayId, breakSlot.Id, lunch, isServiceOptional: true);
        await conferences.SaveChangesAsync();

        var ticketType = TicketType.Create(conference.Id, "Vé thường", "Regular ticket", 0m, 10);
        await services.GetRequiredService<IRepository<TicketType>>().AddAsync(ticketType);
        var session = Session.Create(conference.Id, new SessionDetails(null, "Phiên", "Session", null, null, 60, null));
        await services.GetRequiredService<IRepository<Session>>().AddAsync(session);
        await services.GetRequiredService<IRepository<SessionEquipmentRequest>>()
            .AddAsync(SessionEquipmentRequest.CreatePending(session.Id, microphone, 1));

        return new ServiceSetup(conference.Id, breakSlot.Id, ticketType.Id, session.Id, attendeeId);
    }

    private sealed record ServiceSetup(Guid ConferenceId, Guid BreakId, Guid TicketTypeId, Guid SessionId, Guid AttendeeId);
}
