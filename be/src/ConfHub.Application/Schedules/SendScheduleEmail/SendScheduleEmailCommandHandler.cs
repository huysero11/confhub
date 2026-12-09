using ConfHub.Application.Common.Email;
using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Schedules.SendScheduleEmail;

public sealed class SendScheduleEmailCommandHandler(
    ScheduleEmailContextLoader contextLoader,
    IReadRepository<User> userRepository,
    IEmailSender emailSender) : IRequestHandler<SendScheduleEmailCommand>
{
    public async Task Handle(SendScheduleEmailCommand request, CancellationToken cancellationToken)
    {
        // Dữ liệu có thể đã đổi từ lúc tìm người nhận → tính lại; không còn là người nhận thì không gửi.
        var context = await contextLoader.LoadAsync(request.VersionId, request.PreviousVersionId, cancellationToken);
        if (context is null || !context.Audience.RecipientUserIds.Contains(request.UserId))
        {
            return;
        }

        var recipient = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (recipient is null)
        {
            return;
        }

        // ---------- VAI CỦA NGƯỜI NHẬN ----------
        Guid? registrationId = null;
        foreach (var attendee in context.ApprovedAttendees)
        {
            if (attendee.UserId == recipient.Id)
            {
                registrationId = attendee.RegistrationId;
                break;
            }
        }

        var interestedSessionIds = new HashSet<Guid>();
        foreach (var interestPair in context.Input.InterestPairs)
        {
            if (interestPair.RegistrationId == registrationId)
            {
                interestedSessionIds.Add(interestPair.SessionId);
            }
        }

        // ---------- PHIÊN TRONG EMAIL ----------
        var isFirstPublish = context.Audience.IsFirstPublish;
        var emailSessions = new List<ScheduleEmailSession>();
        foreach (var session in context.Input.Sessions)
        {
            var isSpeaker = IsAcceptedSpeaker(session, recipient.Id);

            // Lần đầu: phiên mình trình bày. Công bố lại: phiên đổi vị trí mà mình trình bày hoặc quan tâm.
            var isIncluded = isFirstPublish
                ? isSpeaker
                : context.Audience.ChangedSessionIds.Contains(session.Id) && (isSpeaker || interestedSessionIds.Contains(session.Id));
            if (!isIncluded)
            {
                continue;
            }

            var newPlacement = ToEmailPlacement(context.Version.FindScheduleItem(session.Id), session, context.Input);
            var oldPlacement = ToEmailPlacement(context.PreviousVersion?.FindScheduleItem(session.Id), session, context.Input);
            emailSessions.Add(new ScheduleEmailSession(session.TitleVi, session.TitleEn, isSpeaker, oldPlacement, newPlacement));
        }

        // Công bố lại mà không còn phiên nào liên quan (dữ liệu vừa đổi) thì không gửi email trống.
        if (!isFirstPublish && emailSessions.Count == 0)
        {
            return;
        }

        var scheduleEmail = new ScheduleEmail(
            recipient.Email,
            recipient.FullName,
            context.Conference.Id,
            context.Conference.NameVi,
            context.Conference.NameEn,
            isFirstPublish,
            registrationId.HasValue,
            emailSessions);

        await emailSender.SendScheduleEmailAsync(scheduleEmail, cancellationToken);
    }

    // ---------- HELPER ----------
    private static bool IsAcceptedSpeaker(Session session, Guid userId)
    {
        foreach (var sessionSpeaker in session.SessionSpeakers)
        {
            if (sessionSpeaker.SpeakerId == userId && sessionSpeaker.InvitationStatus == InvitationStatus.Accepted)
            {
                return true;
            }
        }

        return false;
    }

    // Vị trí đã lưu → ngày, giờ, tên phòng; ngày / phòng đã bị xóa thì coi như chưa có giờ.
    private static ScheduleEmailPlacement? ToEmailPlacement(ScheduleItem? item, Session session, SchedulingInput input)
    {
        if (item is null || !item.IsPlaced)
        {
            return null;
        }

        var day = input.FindDay(item.ConferenceDayId!.Value);
        var room = input.FindRoom(item.RoomId!.Value);
        if (day is null || room is null)
        {
            return null;
        }

        var startTime = item.StartTime!.Value;
        return new ScheduleEmailPlacement(day.Date, startTime, startTime.AddMinutes(session.DurationMinutes), room.Name);
    }
}
