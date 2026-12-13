using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.PublicConferences;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.Registrations.GetMyAgenda;

public sealed class GetMyAgendaQueryHandler(
    ICurrentUser currentUser,
    IReadRepository<Registration> registrationRepository,
    IReadRepository<Conference> conferenceRepository,
    PublicProgramLoader programLoader,
    VenueClock venueClock) : IRequestHandler<GetMyAgendaQuery, MyAgendaResponse>
{
    public async Task<MyAgendaResponse> Handle(GetMyAgendaQuery request, CancellationToken cancellationToken)
    {
        // BR83: chỉ đăng ký còn hiệu lực (chờ duyệt / đã duyệt / chờ chỗ); bị từ chối, đã hủy như chưa đăng ký → 404.
        var registration = await registrationRepository.FirstOrDefaultAsync(
            new RegistrationByUserSpec(request.ConferenceId, currentUser.UserId), cancellationToken);
        if (registration is null
            || registration.Status == RegistrationStatus.Rejected
            || registration.Status == RegistrationStatus.Cancelled)
        {
            throw new NotFoundException(nameof(Registration), request.ConferenceId);
        }

        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = PublicConferenceAccess.EnsurePublic(conference, request.ConferenceId);
        var program = await programLoader.LoadAsync(conference, cancellationToken);

        var interestSessionIds = new HashSet<Guid>();
        foreach (var sessionInterest in registration.SessionInterests)
        {
            interestSessionIds.Add(sessionInterest.SessionId);
        }

        var colorIndexes = new Dictionary<Guid, int>();
        foreach (var track in program.Tracks)
        {
            colorIndexes[track.Id] = track.ColorIndex;
        }

        // ---------- PHIÊN ĐÃ CÓ GIỜ: THEO NGÀY, TRÙNG GIỜ (BR84) ----------
        var days = new List<AgendaDayResponse>();
        var conflictCount = 0;
        foreach (var day in program.Days)
        {
            var daySessions = new List<ProgramSessionResponse>();
            foreach (var session in program.Sessions)
            {
                if (interestSessionIds.Contains(session.Id) && session.Placement?.DayId == day.Id)
                {
                    daySessions.Add(session);
                }
            }

            if (daySessions.Count == 0)
            {
                continue;
            }

            daySessions = daySessions
                .OrderBy(session => session.Placement!.StartTime)
                .ThenBy(session => session.Placement!.RoomName)
                .ToList();
            var items = new List<AgendaItemResponse>();
            foreach (var session in daySessions)
            {
                var placement = session.Placement!;
                var conflictsWith = FindOverlappingSessionIds(session, daySessions);
                conflictCount += conflictsWith.Count;
                items.Add(new AgendaItemResponse(
                    session.Id,
                    session.TitleVi,
                    session.TitleEn,
                    FindColorIndex(colorIndexes, session),
                    placement.StartTime,
                    placement.EndTime,
                    placement.RoomName,
                    GetSpeakerNames(session),
                    conflictsWith));
            }

            days.Add(new AgendaDayResponse(day.Date, items));
        }

        // ---------- PHIÊN CHƯA CÓ GIỜ (chưa công bố, hoặc bản công bố chưa xếp — BR77) ----------
        var unscheduled = new List<AgendaUnscheduledResponse>();
        foreach (var session in program.Sessions)
        {
            if (interestSessionIds.Contains(session.Id) && session.Placement is null)
            {
                unscheduled.Add(new AgendaUnscheduledResponse(
                    session.Id,
                    session.TitleVi,
                    session.TitleEn,
                    FindColorIndex(colorIndexes, session),
                    session.DurationMinutes,
                    GetSpeakerNames(session)));
            }
        }

        // Mỗi cặp trùng được đếm ở cả hai phiên.
        return new MyAgendaResponse(
            program.IsScheduled,
            registration.Status.ToString(),
            conflictCount / 2,
            RegistrationAccess.CanEditInterests(conference, venueClock.UtcNow),
            days,
            unscheduled);
    }

    // Helper của Handle (cùng lớp): phiên cùng ngày có khoảng giờ giao nhau; chạm đầu mút không tính (PROJECT 6.6).
    private static List<Guid> FindOverlappingSessionIds(ProgramSessionResponse session, List<ProgramSessionResponse> daySessions)
    {
        var placement = session.Placement!;
        var overlappingIds = new List<Guid>();
        foreach (var other in daySessions)
        {
            var otherPlacement = other.Placement!;
            if (other.Id != session.Id
                && placement.StartTime < otherPlacement.EndTime
                && otherPlacement.StartTime < placement.EndTime)
            {
                overlappingIds.Add(other.Id);
            }
        }

        return overlappingIds;
    }

    private static int? FindColorIndex(Dictionary<Guid, int> colorIndexes, ProgramSessionResponse session)
    {
        if (session.TrackId is null || !colorIndexes.TryGetValue(session.TrackId.Value, out var colorIndex))
        {
            return null;
        }

        return colorIndex;
    }

    private static List<string> GetSpeakerNames(ProgramSessionResponse session)
    {
        var names = new List<string>();
        foreach (var speaker in session.Speakers)
        {
            names.Add(speaker.FullName);
        }

        return names;
    }
}
