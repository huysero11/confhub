using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Registrations.Messages;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Sessions;
using ConfHub.Infrastructure.IntegrationTests.Messaging;
using ConfHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ConfHub.Infrastructure.IntegrationTests.Persistence;

[Collection(DatabaseCollectionDefinition.Name)]
public class RegistrationPersistenceTests(OutboxFixture fixture)
{
    // ---------- LƯU / ĐỌC ----------

    // Enum lưu chuỗi, dị ứng lưu cờ bit int; phiên quan tâm đọc lại qua aggregate.
    [Fact]
    public async Task RegistrationWithInterestsRoundTrips()
    {
        var setup = await CreateSetupAsync(quota: 10, sessionCount: 2);
        Guid registrationId;
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var registration = Registration.Create(
                setup.ConferenceId,
                setup.AttendeeId,
                setup.TicketTypeId,
                DietType.Vegetarian,
                Allergies.Seafood | Allergies.Gluten,
                setup.SessionIds,
                seatHeld: false,
                requireApproval: true);
            await scope.ServiceProvider.GetRequiredService<IRepository<Registration>>().AddAsync(registration);
            registrationId = registration.Id;
        }

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var registrations = scope.ServiceProvider.GetRequiredService<IRepository<Registration>>();
            var registration = await registrations.FirstOrDefaultAsync(new RegistrationByUserSpec(setup.ConferenceId, setup.AttendeeId));
            Assert.NotNull(registration);
            Assert.Equal(RegistrationStatus.Waitlisted, registration.Status);
            Assert.Equal(DietType.Vegetarian, registration.DietType);
            Assert.Equal(Allergies.Seafood | Allergies.Gluten, registration.Allergies);
            Assert.Equal(2, registration.SessionInterests.Count);

            var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
            var storedStatus = await dbContext.Database.SqlQuery<string>(
                $"SELECT Status AS Value FROM Registrations WHERE Id = {registrationId}").SingleAsync();
            var storedFlags = await dbContext.Database.SqlQuery<int>(
                $"SELECT AllergyFlags AS Value FROM Registrations WHERE Id = {registrationId}").SingleAsync();
            Assert.Equal("Waitlisted", storedStatus);
            Assert.Equal(9, storedFlags);
        }
    }

    // Bỏ phiên khỏi danh sách / từ chối → EF xóa dòng SessionInterests (ClientCascade), không báo lỗi quan hệ bị cắt.
    [Fact]
    public async Task RemovedInterestsAreDeleted()
    {
        var setup = await CreateSetupAsync(quota: 10, sessionCount: 2);
        await AddRegistrationAsync(setup, setup.AttendeeId, setup.SessionIds, seatHeld: true);

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var registrations = scope.ServiceProvider.GetRequiredService<IRepository<Registration>>();
            var registration = await registrations.FirstOrDefaultAsync(new RegistrationByUserSpec(setup.ConferenceId, setup.AttendeeId));
            Assert.NotNull(registration);
            registration.ReplaceInterests([setup.SessionIds[1]]);
            await registrations.SaveChangesAsync();
        }

        Assert.Equal(1, await CountInterestsAsync(setup.SessionIds));

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var registrations = scope.ServiceProvider.GetRequiredService<IRepository<Registration>>();
            var registration = await registrations.FirstOrDefaultAsync(new RegistrationByUserSpec(setup.ConferenceId, setup.AttendeeId));
            Assert.NotNull(registration);
            registration.Reject();
            await registrations.SaveChangesAsync();
        }

        Assert.Equal(0, await CountInterestsAsync(setup.SessionIds));
    }

    // BR61: xóa phiên thì CSDL xóa theo các dấu quan tâm của phiên đó, đăng ký vẫn còn.
    [Fact]
    public async Task DeletingSessionDeletesItsInterests()
    {
        var setup = await CreateSetupAsync(quota: 10, sessionCount: 2);
        await AddRegistrationAsync(setup, setup.AttendeeId, setup.SessionIds, seatHeld: true);

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var sessions = scope.ServiceProvider.GetRequiredService<IRepository<Session>>();
            var session = await sessions.GetByIdAsync(setup.SessionIds[0]);
            Assert.NotNull(session);
            await sessions.DeleteAsync(session);
        }

        Assert.Equal(1, await CountInterestsAsync(setup.SessionIds));
    }

    // ---------- RÀNG BUỘC ----------

    // Mã vé unique có điều kiện: nhiều dòng chưa có mã (null) được; trùng mã → ConflictException.
    [Fact]
    public async Task TicketCodeIsUniqueWhenPresent()
    {
        var setup = await CreateSetupAsync(quota: 10, sessionCount: 1);
        var secondAttendeeId = await CreateUserAsync(RoleCodes.Attendee);
        var thirdAttendeeId = await CreateUserAsync(RoleCodes.Attendee);
        await AddRegistrationAsync(setup, setup.AttendeeId, [], seatHeld: false);
        await AddRegistrationAsync(setup, secondAttendeeId, [], seatHeld: false);

        var approvedId = await AddRegistrationAsync(setup, thirdAttendeeId, [], seatHeld: true, requireApproval: false);

        await using var scope = fixture.Services.CreateAsyncScope();
        var registrations = scope.ServiceProvider.GetRequiredService<IRepository<Registration>>();
        var approved = await registrations.GetByIdAsync(approvedId);
        var waitlisted = await registrations.FirstOrDefaultAsync(new RegistrationByUserSpec(setup.ConferenceId, setup.AttendeeId));
        Assert.NotNull(approved);
        Assert.NotNull(waitlisted);

        // Ép trùng mã qua giá trị theo dõi của EF (Domain luôn sinh mã ngẫu nhiên).
        var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        dbContext.Entry(waitlisted).Property(registration => registration.TicketCode).CurrentValue = approved.TicketCode;
        var exception = await Assert.ThrowsAsync<ConflictException>(() => registrations.SaveChangesAsync());
        Assert.Equal("Duplicate", exception.Code);
    }

    // BR52: hai request cùng giữ chỗ cuối → request lưu sau nhận ConflictException ConcurrencyConflict qua repository.
    [Fact]
    public async Task HoldingLastSeatTwiceIsAConflict()
    {
        var setup = await CreateSetupAsync(quota: 1, sessionCount: 1);
        var secondAttendeeId = await CreateUserAsync(RoleCodes.Attendee);

        await using var firstScope = fixture.Services.CreateAsyncScope();
        await using var secondScope = fixture.Services.CreateAsyncScope();
        var firstTicketTypes = firstScope.ServiceProvider.GetRequiredService<IRepository<TicketType>>();
        var secondTicketTypes = secondScope.ServiceProvider.GetRequiredService<IRepository<TicketType>>();
        var firstCopy = await firstTicketTypes.GetByIdAsync(setup.TicketTypeId);
        var secondCopy = await secondTicketTypes.GetByIdAsync(setup.TicketTypeId);
        Assert.NotNull(firstCopy);
        Assert.NotNull(secondCopy);
        Assert.True(firstCopy.TryHoldSeat());
        Assert.True(secondCopy.TryHoldSeat());

        var firstRegistrations = firstScope.ServiceProvider.GetRequiredService<IRepository<Registration>>();
        var secondRegistrations = secondScope.ServiceProvider.GetRequiredService<IRepository<Registration>>();
        await firstRegistrations.AddAsync(NewRegistration(setup, setup.AttendeeId, [], seatHeld: true, requireApproval: true));
        var exception = await Assert.ThrowsAsync<ConflictException>(
            () => secondRegistrations.AddAsync(NewRegistration(setup, secondAttendeeId, [], seatHeld: true, requireApproval: true)));
        Assert.Equal(RegistrationErrorCodes.ConcurrencyConflict, exception.Code);

        await using var checkScope = fixture.Services.CreateAsyncScope();
        var dbContext = checkScope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        var ticketType = await dbContext.Set<TicketType>().AsNoTracking().SingleAsync(ticketType => ticketType.Id == setup.TicketTypeId);
        Assert.Equal(1, ticketType.HeldCount);
        Assert.Equal(1, await dbContext.Set<Registration>().CountAsync(registration => registration.TicketTypeId == setup.TicketTypeId));
    }

    // ---------- OUTBOX VÀ SEED ----------

    // BR59: duyệt (ở đây: tự duyệt khi tạo) ghi RegistrationApprovedMessage vào outbox cùng giao dịch.
    [Fact]
    public async Task ApprovedRegistrationPublishesMessage()
    {
        var setup = await CreateSetupAsync(quota: 10, sessionCount: 1);
        var registrationId = await AddRegistrationAsync(setup, setup.AttendeeId, [], seatHeld: true, requireApproval: false);

        Assert.True(await WaitUntilConsumedAsync<RegistrationApprovedMessage>(message => message.RegistrationId == registrationId));
    }

    // ---------- HELPER ----------
    private static Registration NewRegistration(
        RegistrationSetup setup,
        Guid userId,
        List<Guid> sessionIds,
        bool seatHeld,
        bool requireApproval)
    {
        return Registration.Create(
            setup.ConferenceId,
            userId,
            setup.TicketTypeId,
            DietType.Regular,
            Allergies.None,
            sessionIds,
            seatHeld,
            requireApproval);
    }

    // Đăng ký giữ chỗ thì tăng HeldCount trong cùng lần lưu như handler thật.
    private async Task<Guid> AddRegistrationAsync(
        RegistrationSetup setup,
        Guid userId,
        List<Guid> sessionIds,
        bool seatHeld,
        bool requireApproval = true)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        if (seatHeld)
        {
            var ticketType = await scope.ServiceProvider.GetRequiredService<IRepository<TicketType>>().GetByIdAsync(setup.TicketTypeId);
            Assert.NotNull(ticketType);
            Assert.True(ticketType.TryHoldSeat());
        }

        var registration = NewRegistration(setup, userId, sessionIds, seatHeld, requireApproval);
        await scope.ServiceProvider.GetRequiredService<IRepository<Registration>>().AddAsync(registration);
        return registration.Id;
    }

    private async Task<int> CountInterestsAsync(List<Guid> sessionIds)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        return await dbContext.Set<SessionInterest>().CountAsync(sessionInterest => sessionIds.Contains(sessionInterest.SessionId));
    }

    private async Task<Guid> CreateUserAsync(string roleCode)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        var role = await dbContext.Set<Role>().SingleAsync(role => role.Code == roleCode);
        var user = User.CreateActive($"registration-{Guid.NewGuid():N}@test.local", "hash", "Minh", role, null);
        await scope.ServiceProvider.GetRequiredService<IRepository<User>>().AddAsync(user);
        return user.Id;
    }

    // Hội nghị Nháp có chủ, một loại vé, vài phiên, một người tham dự (đồng hồ cố định 05/11/2026).
    private async Task<RegistrationSetup> CreateSetupAsync(int quota, int sessionCount)
    {
        var ownerId = await CreateUserAsync(RoleCodes.Organizer);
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
        await services.GetRequiredService<IRepository<Conference>>().AddAsync(conference);

        var ticketType = TicketType.Create(conference.Id, "Vé thường", "Regular ticket", 0m, quota);
        await services.GetRequiredService<IRepository<TicketType>>().AddAsync(ticketType);

        var sessionIds = new List<Guid>();
        var sessions = services.GetRequiredService<IRepository<Session>>();
        for (var i = 0; i < sessionCount; i++)
        {
            var session = Session.Create(conference.Id, new SessionDetails(null, $"Phiên {i}", $"Session {i}", null, null, 60, null));
            await sessions.AddAsync(session);
            sessionIds.Add(session.Id);
        }

        return new RegistrationSetup(conference.Id, ticketType.Id, attendeeId, sessionIds);
    }

    // Chờ tối đa 10 giây tới khi outbox giao message thỏa điều kiện cho consumer (mẫu SessionPersistenceTests).
    private async Task<bool> WaitUntilConsumedAsync<TMessage>(Func<TMessage, bool> matches)
        where TMessage : class
    {
        var stopAt = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < stopAt)
        {
            var isConsumed = fixture.Harness.Consumed
                .Select<TMessage>(message => matches(message.Context.Message))
                .Any();
            if (isConsumed)
            {
                return true;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        return false;
    }

    private sealed record RegistrationSetup(Guid ConferenceId, Guid TicketTypeId, Guid AttendeeId, List<Guid> SessionIds);
}
