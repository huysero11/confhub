using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Schedules;

// BR75: ai nhận email khi công bố một bản. Dùng ở hộp xác nhận công bố (đếm), kết quả công bố và consumer email.
public static class PublishAudienceCalculator
{
    // previousItems: vị trí của bản đang công bố trước đó; null = công bố lần đầu.
    public static PublishAudience Calculate(
        IEnumerable<ScheduleItem> items,
        IEnumerable<ScheduleItem>? previousItems,
        SchedulingInput input,
        IReadOnlyList<ApprovedAttendee> approvedAttendees)
    {
        var isFirstPublish = previousItems is null;
        var changedSessionIds = new HashSet<Guid>();
        if (previousItems is not null)
        {
            changedSessionIds = FindChangedSessionIds(items, previousItems);
        }

        var recipientUserIds = new HashSet<Guid>();

        // Người tham dự: lần đầu mọi người đã duyệt; lần sau người quan tâm ít nhất một phiên đổi vị trí.
        var userIdsByRegistration = new Dictionary<Guid, Guid>();
        foreach (var attendee in approvedAttendees)
        {
            userIdsByRegistration[attendee.RegistrationId] = attendee.UserId;
            if (isFirstPublish)
            {
                recipientUserIds.Add(attendee.UserId);
            }
        }

        if (!isFirstPublish)
        {
            foreach (var interestPair in input.InterestPairs)
            {
                if (changedSessionIds.Contains(interestPair.SessionId)
                    && userIdsByRegistration.TryGetValue(interestPair.RegistrationId, out var userId))
                {
                    recipientUserIds.Add(userId);
                }
            }
        }

        // Diễn giả đã nhận lời: lần đầu mọi phiên; lần sau chỉ phiên đổi vị trí. HashSet gộp người có cả hai vai.
        foreach (var session in input.Sessions)
        {
            if (!isFirstPublish && !changedSessionIds.Contains(session.Id))
            {
                continue;
            }

            foreach (var sessionSpeaker in session.SessionSpeakers)
            {
                if (sessionSpeaker.InvitationStatus == InvitationStatus.Accepted)
                {
                    recipientUserIds.Add(sessionSpeaker.SpeakerId);
                }
            }
        }

        return new PublishAudience(isFirstPublish, changedSessionIds, recipientUserIds);
    }

    // Phiên đổi vị trí: có dòng ở cả hai bản mà khác ngày, giờ hoặc phòng (kể cả đã xếp ↔ chưa xếp) — cùng cách đếm D
    // của T2.5. Phiên chỉ có ở bản mới (thêm sau) không tính.
    public static HashSet<Guid> FindChangedSessionIds(IEnumerable<ScheduleItem> items, IEnumerable<ScheduleItem> previousItems)
    {
        var previousItemsBySession = new Dictionary<Guid, ScheduleItem>();
        foreach (var previousItem in previousItems)
        {
            previousItemsBySession[previousItem.SessionId] = previousItem;
        }

        var changedSessionIds = new HashSet<Guid>();
        foreach (var item in items)
        {
            if (previousItemsBySession.TryGetValue(item.SessionId, out var previousItem) && !HasSamePlacement(item, previousItem))
            {
                changedSessionIds.Add(item.SessionId);
            }
        }

        return changedSessionIds;
    }

    private static bool HasSamePlacement(ScheduleItem first, ScheduleItem second)
    {
        return first.ConferenceDayId == second.ConferenceDayId
            && first.StartTime == second.StartTime
            && first.RoomId == second.RoomId;
    }
}
