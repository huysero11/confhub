using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Application.Speakers;
using ConfHub.Application.Tracks.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Schedules.GetScheduleVersion;

public sealed class GetScheduleVersionQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<ScheduleVersion> versionRepository,
    IReadRepository<Track> trackRepository,
    IReadRepository<User> userRepository,
    SchedulingInputLoader inputLoader,
    VenueClock venueClock) : IRequestHandler<GetScheduleVersionQuery, ScheduleVersionDetailResponse>
{
    public async Task<ScheduleVersionDetailResponse> Handle(GetScheduleVersionQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var version = await versionRepository.FirstOrDefaultAsync(
            new ScheduleVersionWithItemsByIdSpec(request.VersionId), cancellationToken);
        if (version is null || version.ConferenceId != conference.Id)
        {
            throw new NotFoundException(nameof(ScheduleVersion), request.VersionId);
        }

        int? baseNumber = null;
        if (version.BaseVersionId.HasValue)
        {
            var baseVersion = await versionRepository.GetByIdAsync(version.BaseVersionId.Value, cancellationToken);
            baseNumber = baseVersion?.Number;
        }

        var status = version.GetStatus(venueClock.UtcNow);
        if (status == ScheduleVersionStatus.Running || status == ScheduleVersionStatus.Failed)
        {
            return CreateResponse(version, status, baseNumber, [], [], [], [], [], null);
        }

        // BR68: kiểm lại theo dữ liệu hiện tại, không dựa vào chỉ số đã lưu lúc chạy.
        var input = await inputLoader.LoadAsync(conference, cancellationToken);
        var model = SchedulingModel.Build(input);
        var evaluation = ScheduleEvaluator.Evaluate(model, version.Items, version.Weights);

        var dayResponses = new List<ScheduleDayResponse>();
        foreach (var day in input.Days)
        {
            var breaks = new List<BreakSlotResponse>();
            foreach (var breakSlot in day.Breaks.OrderBy(breakSlot => breakSlot.Time.Start))
            {
                breaks.Add(BreakSlotResponse.FromBreakSlot(breakSlot));
            }

            dayResponses.Add(new ScheduleDayResponse(day.Id, day.Date, day.Hours.Start, day.Hours.End, breaks));
        }

        var roomResponses = new List<ScheduleRoomResponse>();
        foreach (var room in input.Rooms)
        {
            roomResponses.Add(new ScheduleRoomResponse(room.Id, room.Name, room.Capacity));
        }

        // Màu track theo thứ tự tạo (BR28) — cùng cách đánh số với chương trình công khai.
        var tracks = await trackRepository.ListAsync(new TracksByConferenceSpec(conference.Id), cancellationToken);
        var trackResponses = new List<ScheduleTrackResponse>();
        for (var colorIndex = 0; colorIndex < tracks.Count; colorIndex++)
        {
            var track = tracks[colorIndex];
            trackResponses.Add(new ScheduleTrackResponse(track.Id, track.NameVi, track.NameEn, colorIndex));
        }

        var profiles = await SpeakerProfileLoader.LoadForSessionsAsync(userRepository, input.Sessions, cancellationToken);
        var itemResponses = CreateItemResponses(input, version, profiles);

        return CreateResponse(
            version,
            status,
            baseNumber,
            dayResponses,
            roomResponses,
            trackResponses,
            itemResponses,
            evaluation.Violations,
            evaluation.Metrics);
    }

    // ---------- DỰNG RESPONSE ----------
    private static ScheduleVersionDetailResponse CreateResponse(
        ScheduleVersion version,
        ScheduleVersionStatus status,
        int? baseNumber,
        List<ScheduleDayResponse> days,
        List<ScheduleRoomResponse> rooms,
        List<ScheduleTrackResponse> tracks,
        List<ScheduleItemResponse> items,
        List<ScheduleViolationResponse> violations,
        ScheduleMetricsResponse? metrics)
    {
        return new ScheduleVersionDetailResponse(
            version.Id,
            version.Number,
            status.ToString(),
            version.Method.ToString(),
            ScheduleWeightsResponse.FromWeights(version.Weights),
            version.BaseVersionId,
            baseNumber,
            version.CreatedAt,
            version.PublishedAt,
            version.DurationMs,
            days,
            rooms,
            tracks,
            items,
            violations,
            metrics);
    }

    // Mỗi phiên hiện có một dòng, theo thứ tự tạo; phiên chưa có dòng trong bản là phiên mới (BR67).
    private static List<ScheduleItemResponse> CreateItemResponses(
        SchedulingInput input,
        ScheduleVersion version,
        Dictionary<Guid, SpeakerProfile> profiles)
    {
        var itemsBySession = new Dictionary<Guid, ScheduleItem>();
        foreach (var item in version.Items)
        {
            itemsBySession[item.SessionId] = item;
        }

        var approvedInterestCounts = new Dictionary<Guid, int>();
        foreach (var interestPair in input.InterestPairs)
        {
            approvedInterestCounts.TryGetValue(interestPair.SessionId, out var count);
            approvedInterestCounts[interestPair.SessionId] = count + 1;
        }

        var itemResponses = new List<ScheduleItemResponse>();
        foreach (var session in input.Sessions)
        {
            var speakers = new List<ScheduleSpeakerResponse>();
            foreach (var sessionSpeaker in session.SessionSpeakers)
            {
                if (sessionSpeaker.InvitationStatus == InvitationStatus.Accepted)
                {
                    speakers.Add(new ScheduleSpeakerResponse(sessionSpeaker.SpeakerId, profiles[sessionSpeaker.SpeakerId].FullName));
                }
            }

            // Quy mô (H4) = quy mô BTC nhập, không có thì số người đã duyệt quan tâm (PROJECT.md 6.6 ý 5).
            approvedInterestCounts.TryGetValue(session.Id, out var interestCount);
            var size = session.ExpectedSize ?? interestCount;

            itemsBySession.TryGetValue(session.Id, out var item);
            SchedulePlacementResponse? placement = null;
            if (item is not null && item.IsPlaced)
            {
                var startTime = item.StartTime!.Value;
                var endTime = startTime.AddMinutes(session.DurationMinutes);
                placement = new SchedulePlacementResponse(item.ConferenceDayId!.Value, startTime, endTime, item.RoomId!.Value);
            }

            itemResponses.Add(new ScheduleItemResponse(
                session.Id,
                session.TitleVi,
                session.TitleEn,
                session.TrackId,
                session.DurationMinutes,
                size,
                session.ExpectedSize is null,
                interestCount,
                speakers,
                placement,
                item?.IsLocked ?? false,
                UnplacedReasons.Parse(item?.UnplacedReason),
                item is null));
        }

        return itemResponses;
    }
}
