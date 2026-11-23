using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Sessions.Messages;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using ConfHub.Domain.Speakers;
using ConfHub.Infrastructure.IntegrationTests.Messaging;
using ConfHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ConfHub.Infrastructure.IntegrationTests.Persistence;

[Collection(DatabaseCollectionDefinition.Name)]
public class SessionPersistenceTests(OutboxFixture fixture)
{
    // ---------- PHIÊN VÀ LỜI MỜI ----------

    // Lời mời lưu trạng thái dạng chuỗi và đọc lại đúng qua aggregate.
    [Fact]
    public async Task SessionWithInvitationsRoundTrips()
    {
        Guid sessionId;
        Guid speakerId;
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            var conference = await CreateConferenceAsync(services);
            speakerId = (await CreateUserAsync(services)).Id;
            var session = Session.Create(conference.Id, Details(null));
            var sessions = services.GetRequiredService<IRepository<Session>>();
            await sessions.AddAsync(session);
            session.InviteSpeaker(speakerId);
            session.RespondInvitation(speakerId, InvitationStatus.Accepted);
            await sessions.SaveChangesAsync();
            sessionId = session.Id;
        }

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var sessions = scope.ServiceProvider.GetRequiredService<IRepository<Session>>();
            var session = await sessions.FirstOrDefaultAsync(new SessionWithSpeakersByIdSpec(sessionId));
            Assert.NotNull(session);
            Assert.Equal(InvitationStatus.Accepted, session.FindSessionSpeaker(speakerId)?.InvitationStatus);

            var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
            var storedStatus = await dbContext.Database.SqlQuery<string>(
                $"SELECT InvitationStatus AS Value FROM SessionSpeakers WHERE SessionId = {sessionId}").SingleAsync();
            Assert.Equal("Accepted", storedStatus);
        }
    }

    // BR33: mời diễn giả ghi message gửi email vào outbox cùng giao dịch, message chỉ mang Id.
    [Fact]
    public async Task InvitingSpeakerPublishesInvitationMessage()
    {
        Guid sessionId;
        Guid speakerId;
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            var conference = await CreateConferenceAsync(services);
            speakerId = (await CreateUserAsync(services)).Id;
            var session = Session.Create(conference.Id, Details(null));
            var sessions = services.GetRequiredService<IRepository<Session>>();
            await sessions.AddAsync(session);
            session.InviteSpeaker(speakerId);
            await sessions.SaveChangesAsync();
            sessionId = session.Id;
        }

        Assert.True(await WaitUntilConsumedAsync<SendSpeakerInvitationEmailMessage>(
            message => message.SessionId == sessionId && message.SpeakerId == speakerId));
    }

    // BR35: gỡ diễn giả còn Pending ghi message báo gỡ vào outbox cùng giao dịch.
    [Fact]
    public async Task RemovingSpeakerPublishesRemovalMessage()
    {
        Guid sessionId;
        Guid speakerId;
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            var conference = await CreateConferenceAsync(services);
            speakerId = (await CreateUserAsync(services)).Id;
            var session = Session.Create(conference.Id, Details(null));
            var sessions = services.GetRequiredService<IRepository<Session>>();
            await sessions.AddAsync(session);
            session.InviteSpeaker(speakerId);
            await sessions.SaveChangesAsync();
            session.RemoveSpeaker(speakerId);
            await sessions.SaveChangesAsync();
            sessionId = session.Id;
        }

        Assert.True(await WaitUntilConsumedAsync<SendSpeakerRemovedEmailMessage>(
            message => message.SessionId == sessionId && message.SpeakerId == speakerId));
    }

    // BR24 + BR28: xóa hội nghị có phiên gắn track, lời mời và giờ rảnh → xóa hết, không vướng khóa ngoại NoAction.
    [Fact]
    public async Task DeletingConferenceRemovesSessionsInvitationsAndAvailability()
    {
        Guid conferenceId;
        Guid speakerId;
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            var conference = await CreateConferenceAsync(services);
            conferenceId = conference.Id;
            var speaker = await CreateUserAsync(services);
            speakerId = speaker.Id;
            var track = Track.Create(conference.Id, "Công nghệ", "Technology");
            await services.GetRequiredService<IRepository<Track>>().AddAsync(track);
            var session = Session.Create(conference.Id, Details(track.Id));
            session.InviteSpeaker(speaker.Id);
            await services.GetRequiredService<IRepository<Session>>().AddAsync(session);
            var dayId = conference.Days.First().Id;
            await services.GetRequiredService<IRepository<SpeakerAvailability>>().AddAsync(
                SpeakerAvailability.Create(dayId, speaker.Id, Range(9, 0, 10, 0)));
        }

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var conferences = scope.ServiceProvider.GetRequiredService<IRepository<Conference>>();
            var conference = await conferences.GetByIdAsync(conferenceId);
            Assert.NotNull(conference);
            await conferences.DeleteAsync(conference);
        }

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
            Assert.False(await dbContext.Set<Session>().AnyAsync(session => session.ConferenceId == conferenceId));
            Assert.False(await dbContext.Set<Track>().AnyAsync(track => track.ConferenceId == conferenceId));
            var invitationCount = await dbContext.Database.SqlQuery<int>(
                $"SELECT COUNT(*) AS Value FROM SessionSpeakers WHERE SpeakerId = {speakerId}").SingleAsync();
            Assert.Equal(0, invitationCount);
            Assert.False(await dbContext.Set<SpeakerAvailability>().AnyAsync(availability => availability.SpeakerId == speakerId));
        }
    }

    // ---------- GIỜ RẢNH ----------

    // BR25: gỡ ngày đã nạp thì giờ rảnh của ngày đó bị xóa theo, ngày khác giữ nguyên.
    [Fact]
    public async Task RemovingDayDeletesItsAvailability()
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var conference = await CreateConferenceAsync(services);
        var speaker = await CreateUserAsync(services);
        var days = conference.Days.OrderBy(day => day.Date).ToList();
        var availabilities = services.GetRequiredService<IRepository<SpeakerAvailability>>();
        await availabilities.AddAsync(SpeakerAvailability.Create(days[0].Id, speaker.Id, Range(9, 0, 10, 0)));
        await availabilities.AddAsync(SpeakerAvailability.Create(days[1].Id, speaker.Id, Range(9, 0, 10, 0)));

        conference.RemoveDay(days[0].Id);
        await services.GetRequiredService<IRepository<Conference>>().SaveChangesAsync();

        var dbContext = services.GetRequiredService<ConfHubDbContext>();
        var remainingDayIds = await dbContext.Set<SpeakerAvailability>()
            .Where(availability => availability.SpeakerId == speaker.Id)
            .Select(availability => availability.ConferenceDayId)
            .ToListAsync();
        Assert.Equal([days[1].Id], remainingDayIds);
    }

    // BR39: thay cả bộ — dòng cũ mất, dòng mới có, TimeRange ra đúng 2 cột.
    [Fact]
    public async Task ReplaceRangeSwapsRowsInOneSave()
    {
        Guid speakerId;
        Guid dayId;
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            var conference = await CreateConferenceAsync(services);
            speakerId = (await CreateUserAsync(services)).Id;
            dayId = conference.Days.First().Id;
            var availabilities = services.GetRequiredService<IRepository<SpeakerAvailability>>();
            var oldAvailability = SpeakerAvailability.Create(dayId, speakerId, Range(9, 0, 10, 0));
            await availabilities.AddAsync(oldAvailability);

            var newAvailabilities = new List<SpeakerAvailability>
            {
                SpeakerAvailability.Create(dayId, speakerId, Range(13, 0, 14, 0)),
                SpeakerAvailability.Create(dayId, speakerId, Range(15, 0, 16, 30))
            };
            await availabilities.ReplaceRangeAsync([oldAvailability], newAvailabilities);
        }

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ConfHubDbContext>();
            var availabilities = await dbContext.Set<SpeakerAvailability>()
                .Where(availability => availability.SpeakerId == speakerId)
                .ToListAsync();
            Assert.Equal(2, availabilities.Count);
            Assert.DoesNotContain(availabilities, availability => availability.Time == Range(9, 0, 10, 0));
            Assert.Contains(availabilities, availability => availability.Time == Range(15, 0, 16, 30));

            var endTimes = await dbContext.Database.SqlQuery<TimeOnly>(
                $"SELECT EndTime AS Value FROM SpeakerAvailabilities WHERE SpeakerId = {speakerId} AND ConferenceDayId = {dayId}")
                .ToListAsync();
            Assert.Contains(new TimeOnly(16, 30), endTimes);
        }
    }

    // ---------- HELPER ----------
    private static SessionDetails Details(Guid? trackId)
    {
        return new SessionDetails(trackId, "Phiên", "Session", null, null, 60, null);
    }

    private static TimeRange Range(int startHour, int startMinute, int endHour, int endMinute)
    {
        return TimeRange.Create(new TimeOnly(startHour, startMinute), new TimeOnly(endHour, endMinute));
    }

    private static async Task<User> CreateUserAsync(IServiceProvider services)
    {
        var dbContext = services.GetRequiredService<ConfHubDbContext>();
        var role = await dbContext.Set<Role>().SingleAsync(role => role.Code == RoleCodes.Attendee);
        var user = User.CreateActive($"speaker-{Guid.NewGuid():N}@test.local", "hash", "Long", role, null);
        await services.GetRequiredService<IRepository<User>>().AddAsync(user);
        return user;
    }

    private static async Task<Conference> CreateConferenceAsync(IServiceProvider services)
    {
        var dbContext = services.GetRequiredService<ConfHubDbContext>();
        var role = await dbContext.Set<Role>().SingleAsync(role => role.Code == RoleCodes.Organizer);
        var owner = User.CreateActive($"session-{Guid.NewGuid():N}@test.local", "hash", "Lan", role, "Trường");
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

    // Outbox gửi đi chạy nền → chờ tối đa `timeout` tới khi consumer rỗng của fixture nhận message (mẫu OutboxTests).
    // Chờ tối đa 10 giây tới khi outbox giao message thỏa điều kiện cho consumer.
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
}
