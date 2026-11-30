using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Infrastructure.IntegrationTests.Messaging;
using ConfHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ConfHub.Infrastructure.IntegrationTests.Persistence;

[Collection(DatabaseCollectionDefinition.Name)]
public class TicketTypePersistenceTests(OutboxFixture fixture)
{
    // Lưu và đọc lại bằng context mới: giá decimal(12,0), HeldCount 0; xóa hội nghị Nháp thì loại vé xóa theo.
    [Fact]
    public async Task TicketTypeRoundTripsAndIsDeletedWithConference()
    {
        Guid conferenceId;
        Guid ticketTypeId;
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var conference = await CreateConferenceAsync(scope.ServiceProvider);
            conferenceId = conference.Id;
            var ticketType = TicketType.Create(conferenceId, " Vé thường ", " Regular ticket ", 300_000m, 250);
            await scope.ServiceProvider.GetRequiredService<IRepository<TicketType>>().AddAsync(ticketType);
            ticketTypeId = ticketType.Id;
        }

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
            var ticketType = await dbContext.Set<TicketType>().SingleAsync(ticketType => ticketType.Id == ticketTypeId);
            Assert.Equal("Vé thường", ticketType.NameVi);
            Assert.Equal("Regular ticket", ticketType.NameEn);
            Assert.Equal(300_000m, ticketType.Price);
            Assert.Equal(250, ticketType.Quota);
            Assert.Equal(0, ticketType.HeldCount);

            var conferences = scope.ServiceProvider.GetRequiredService<IRepository<Conference>>();
            var conference = await conferences.GetByIdAsync(conferenceId);
            Assert.NotNull(conference);
            await conferences.DeleteAsync(conference);
        }

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
            Assert.False(await dbContext.Set<TicketType>().AnyAsync(ticketType => ticketType.Id == ticketTypeId));
        }
    }

    // HeldCount là concurrency token: hai context cùng đọc rồi cùng đổi, context lưu sau gặp DbUpdateConcurrencyException
    // (cơ chế chống giành chỗ cuối của T4.4 — BR52).
    [Fact]
    public async Task HeldCountIsAConcurrencyToken()
    {
        Guid ticketTypeId;
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var conference = await CreateConferenceAsync(scope.ServiceProvider);
            var ticketType = TicketType.Create(conference.Id, "Vé thường", "Regular ticket", 0m, 1);
            await scope.ServiceProvider.GetRequiredService<IRepository<TicketType>>().AddAsync(ticketType);
            ticketTypeId = ticketType.Id;
        }

        await using var firstScope = fixture.Services.CreateAsyncScope();
        await using var secondScope = fixture.Services.CreateAsyncScope();
        var firstContext = firstScope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        var secondContext = secondScope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
        var firstCopy = await firstContext.Set<TicketType>().SingleAsync(ticketType => ticketType.Id == ticketTypeId);
        var secondCopy = await secondContext.Set<TicketType>().SingleAsync(ticketType => ticketType.Id == ticketTypeId);

        // T4.1 chưa có hàm giữ chỗ → đổi trực tiếp giá trị theo dõi của EF.
        firstContext.Entry(firstCopy).Property(ticketType => ticketType.HeldCount).CurrentValue = 1;
        secondContext.Entry(secondCopy).Property(ticketType => ticketType.HeldCount).CurrentValue = 1;

        await firstContext.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondContext.SaveChangesAsync());
    }

    // Helper của các test (cùng lớp): Hội nghị Nháp có chủ, đồng hồ cố định 05/11/2026.
    private static async Task<Conference> CreateConferenceAsync(IServiceProvider services)
    {
        var dbContext = services.GetRequiredService<ConfHubDbContext>();
        var role = await dbContext.Set<Role>().SingleAsync(role => role.Code == RoleCodes.Organizer);
        var owner = User.CreateActive($"tickets-{Guid.NewGuid():N}@test.local", "hash", "Lan", role, "Trường");
        await services.GetRequiredService<IRepository<User>>().AddAsync(owner);
        var details = new ConferenceDetails(
            "Hội nghị",
            "Conference",
            null,
            null,
            "Hà Nội",
            new DateTime(2026, 12, 1, 16, 59, 0, DateTimeKind.Utc),
            true);
        var conference = Conference.Create(
            owner.Id,
            details,
            new DateOnly(2026, 12, 3),
            new DateOnly(2026, 12, 4),
            TimeRange.Create(new TimeOnly(8, 0), new TimeOnly(17, 0)),
            new DateOnly(2026, 11, 5),
            new DateTime(2026, 11, 5, 3, 0, 0, DateTimeKind.Utc),
            TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"));
        await services.GetRequiredService<IRepository<Conference>>().AddAsync(conference);
        return conference;
    }
}
