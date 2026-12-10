using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Conferences;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Application.Speakers;
using ConfHub.Application.Tracks.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Schedules;

// Chi tiết một bản lịch đã kiểm lại theo dữ liệu hiện tại (BR68). GET chi tiết, đặt phiên, bỏ xếp cùng trả dạng này
// để giao diện thay luôn dữ liệu trong cache.
public sealed class ScheduleVersionDetailBuilder(
    IReadRepository<ScheduleVersion> versionRepository,
    IReadRepository<Track> trackRepository,
    IReadRepository<User> userRepository,
    IReadRepository<Registration> registrationRepository,
    SchedulingInputLoader inputLoader)
{
    // loadedInput: dữ liệu bên gọi đã đọc (đặt / bỏ xếp) để khỏi đọc lại; null thì tự đọc khi cần.
    public async Task<ScheduleVersionDetailResponse> BuildAsync(
        Conference conference,
        ScheduleVersion version,
        DateTime nowUtc,
        SchedulingInput? loadedInput,
        CancellationToken cancellationToken)
    {
        int? baseNumber = null;
        ScheduleVersion? baseVersion = null;
        if (version.BaseVersionId.HasValue)
        {
            baseVersion = await versionRepository.FirstOrDefaultAsync(
                new ScheduleVersionWithItemsByIdSpec(version.BaseVersionId.Value), cancellationToken);
            baseNumber = baseVersion?.Number;
        }

        var status = version.GetStatus(nowUtc);
        if (status == ScheduleVersionStatus.Running || status == ScheduleVersionStatus.Failed)
        {
            return CreateResponse(version, status, baseNumber, [], [], [], [], [], null, null);
        }

        // BR68: kiểm lại theo dữ liệu hiện tại, không dựa vào chỉ số đã lưu lúc chạy.
        var input = loadedInput ?? await inputLoader.LoadAsync(conference, cancellationToken);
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

        // BR79: phiên bị dời so với bản gốc — cùng cách đếm "phiên đổi vị trí" khi công bố (D của T2.5).
        var movedSessionIds = new HashSet<Guid>();
        var metrics = evaluation.Metrics;
        if (baseVersion is not null)
        {
            movedSessionIds = PublishAudienceCalculator.FindChangedSessionIds(version.Items, baseVersion.Items);
            metrics = metrics with { DisruptedCount = movedSessionIds.Count };
        }

        var profiles = await SpeakerProfileLoader.LoadForSessionsAsync(userRepository, input.Sessions, cancellationToken);
        var itemResponses = CreateItemResponses(input, version, baseVersion, movedSessionIds, profiles);

        // Hộp xác nhận công bố chỉ có ở bản nháp (UC17 bước 2).
        SchedulePublishCheckResponse? publishCheck = null;
        if (status == ScheduleVersionStatus.Draft)
        {
            publishCheck = await CreatePublishCheckAsync(conference.Id, version, input, itemResponses, evaluation, cancellationToken);
        }

        return CreateResponse(
            version,
            status,
            baseNumber,
            dayResponses,
            roomResponses,
            trackResponses,
            itemResponses,
            evaluation.Violations,
            metrics,
            publishCheck);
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
        ScheduleMetricsResponse? metrics,
        SchedulePublishCheckResponse? publishCheck)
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
            metrics,
            publishCheck);
    }

    // Mỗi phiên hiện có một dòng, theo thứ tự tạo; phiên chưa có dòng trong bản là phiên mới (BR67).
    private static List<ScheduleItemResponse> CreateItemResponses(
        SchedulingInput input,
        ScheduleVersion version,
        ScheduleVersion? baseVersion,
        HashSet<Guid> movedSessionIds,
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
            var placement = ToPlacementResponse(item, session.DurationMinutes);

            SchedulePlacementResponse? basePlacement = null;
            if (baseVersion is not null && movedSessionIds.Contains(session.Id))
            {
                basePlacement = ToPlacementResponse(baseVersion.FindScheduleItem(session.Id), session.DurationMinutes);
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
                item is null,
                basePlacement));
        }

        return itemResponses;
    }

    // Helper của CreateItemResponses (cùng lớp): vị trí đã lưu → ngày, giờ bắt đầu – kết thúc, phòng; chưa xếp → null.
    private static SchedulePlacementResponse? ToPlacementResponse(ScheduleItem? item, int durationMinutes)
    {
        if (item is null || !item.IsPlaced)
        {
            return null;
        }

        var startTime = item.StartTime!.Value;
        var endTime = startTime.AddMinutes(durationMinutes);
        return new SchedulePlacementResponse(item.ConferenceDayId!.Value, startTime, endTime, item.RoomId!.Value);
    }

    // ---------- HỘP CÔNG BỐ ----------
    private async Task<SchedulePublishCheckResponse> CreatePublishCheckAsync(
        Guid conferenceId,
        ScheduleVersion version,
        SchedulingInput input,
        List<ScheduleItemResponse> itemResponses,
        ScheduleEvaluation evaluation,
        CancellationToken cancellationToken)
    {
        var publishedVersion = await versionRepository.FirstOrDefaultAsync(
            new PublishedScheduleVersionByConferenceSpec(conferenceId), cancellationToken);
        var approvedAttendees = await registrationRepository.ListAsync(new ApprovedAttendeesSpec(conferenceId), cancellationToken);
        var audience = PublishAudienceCalculator.Calculate(version.Items, publishedVersion?.Items, input, approvedAttendees);

        // Phiên chưa xếp gồm cả phiên mới chưa có dòng trong bản (BR73).
        var unplacedCount = 0;
        foreach (var itemResponse in itemResponses)
        {
            if (itemResponse.Placement is null)
            {
                unplacedCount++;
            }
        }

        return new SchedulePublishCheckResponse(
            unplacedCount,
            evaluation.Violations.Count,
            audience.IsFirstPublish,
            audience.ChangedSessionIds.Count,
            audience.RecipientUserIds.Count);
    }
}
