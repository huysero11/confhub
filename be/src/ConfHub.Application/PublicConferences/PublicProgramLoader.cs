using ConfHub.Application.Common.Caching;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Rooms.Specifications;
using ConfHub.Application.Schedules;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Application.Tracks.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.PublicConferences;

// Chương trình công khai dùng chung cho trang hội nghị, lịch của tôi và lời mời trình bày.
// Cache-aside: hội nghị đã công bố thì đọc cache trước; không có thì đọc CSDL rồi ghi cache (hết hạn sau ít phút,
// công bố lại thì xóa — PublishScheduleVersionCommandHandler). Chưa công bố thì không cache vì BTC còn sửa nhiều.
public sealed class PublicProgramLoader(
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Track> trackRepository,
    IReadRepository<Session> sessionRepository,
    IReadRepository<User> userRepository,
    IReadRepository<Room> roomRepository,
    IReadRepository<ScheduleVersion> versionRepository,
    IProgramCache programCache,
    VenueClock venueClock)
{
    // Chỉ hội nghị đã công bố (đang diễn ra / đã kết thúc) mới có thể có bản Published.
    public static bool IsScheduledStatus(ConferenceStatus status)
    {
        return status == ConferenceStatus.Scheduled || status == ConferenceStatus.Finished;
    }

    public async Task<PublicProgram> LoadAsync(Conference conference, CancellationToken cancellationToken)
    {
        var mayBeScheduled = IsScheduledStatus(conference.GetStatus(venueClock.UtcNow));
        if (mayBeScheduled)
        {
            var cachedProgram = await programCache.GetAsync(conference.Id, cancellationToken);
            if (cachedProgram is not null)
            {
                return cachedProgram;
            }
        }

        var program = await BuildAsync(conference.Id, mayBeScheduled, cancellationToken);
        if (program.IsScheduled)
        {
            await programCache.SetAsync(conference.Id, program, cancellationToken);
        }

        return program;
    }

    // ---------- ĐỌC CSDL ----------

    // Helper của BuildAsync (cùng lớp): ngày theo thứ tự ngày, khung nghỉ theo giờ.
    private static List<ScheduleDayResponse> BuildDays(Conference conference)
    {
        var days = new List<ScheduleDayResponse>();
        foreach (var day in conference.Days.OrderBy(day => day.Date))
        {
            var breaks = new List<BreakSlotResponse>();
            foreach (var breakSlot in day.Breaks.OrderBy(breakSlot => breakSlot.Time.Start))
            {
                breaks.Add(BreakSlotResponse.FromBreakSlot(breakSlot));
            }

            days.Add(new ScheduleDayResponse(day.Id, day.Date, day.Hours.Start, day.Hours.End, breaks));
        }

        return days;
    }

    // Helper của BuildAsync (cùng lớp): vị trí của phiên trong bản công bố; giờ kết thúc = giờ bắt đầu + thời lượng hiện tại của phiên.
    private static ProgramPlacementResponse? FindPlacement(
        ScheduleVersion? publishedVersion,
        Session session,
        Dictionary<Guid, string> roomNames)
    {
        var item = publishedVersion?.FindScheduleItem(session.Id);
        if (item is null || !item.IsPlaced || !roomNames.TryGetValue(item.RoomId!.Value, out var roomName))
        {
            return null;
        }

        var startTime = item.StartTime!.Value;
        return new ProgramPlacementResponse(
            item.ConferenceDayId!.Value,
            startTime,
            startTime.AddMinutes(session.DurationMinutes),
            roomName);
    }

    // Helper của LoadAsync (cùng lớp): dựng chương trình từ CSDL — ngày, track, phiên + diễn giả, vị trí theo bản Published.
    private async Task<PublicProgram> BuildAsync(Guid conferenceId, bool mayBeScheduled, CancellationToken cancellationToken)
    {
        var conference = await conferenceRepository.FirstOrDefaultAsync(new ConferenceWithDaysByIdSpec(conferenceId), cancellationToken)
            ?? throw new InvalidOperationException("The conference must exist.");
        var days = BuildDays(conference);

        // Track đã sắp theo thời điểm tạo → vị trí trong danh sách là số màu (như G3).
        var tracks = await trackRepository.ListAsync(new TracksByConferenceSpec(conferenceId), cancellationToken);
        var programTracks = new List<ProgramTrackResponse>();
        for (var colorIndex = 0; colorIndex < tracks.Count; colorIndex++)
        {
            var track = tracks[colorIndex];
            programTracks.Add(new ProgramTrackResponse(track.Id, track.NameVi, track.NameEn, colorIndex));
        }

        ScheduleVersion? publishedVersion = null;
        if (mayBeScheduled)
        {
            publishedVersion = await versionRepository.FirstOrDefaultAsync(
                new PublishedScheduleVersionByConferenceSpec(conferenceId), cancellationToken);
        }

        var roomNames = new Dictionary<Guid, string>();
        if (publishedVersion is not null)
        {
            foreach (var room in await roomRepository.ListAsync(new RoomsByConferenceSpec(conferenceId), cancellationToken))
            {
                roomNames[room.Id] = room.Name;
            }
        }

        var sessions = await sessionRepository.ListAsync(new SessionsByConferenceSpec(conferenceId), cancellationToken);
        var profiles = await PublicSpeakerLoader.LoadAcceptedAsync(userRepository, sessions, cancellationToken);
        var programSessions = new List<ProgramSessionResponse>();
        foreach (var session in sessions)
        {
            var speakers = new List<ProgramSpeakerResponse>();
            foreach (var sessionSpeaker in PublicSpeakerLoader.AcceptedSessionSpeakers(session))
            {
                if (profiles.TryGetValue(sessionSpeaker.SpeakerId, out var profile))
                {
                    speakers.Add(new ProgramSpeakerResponse(profile.FullName, profile.Organization));
                }
            }

            programSessions.Add(new ProgramSessionResponse(
                session.Id,
                session.TitleVi,
                session.TitleEn,
                session.TrackId,
                session.DurationMinutes,
                speakers,
                FindPlacement(publishedVersion, session, roomNames)));
        }

        return new PublicProgram(publishedVersion is not null, programTracks, days, programSessions);
    }
}
