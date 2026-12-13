using ConfHub.Application.Common.Caching;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Schedules;
using MediatR;

namespace ConfHub.Application.Schedules.PublishScheduleVersion;

public sealed class PublishScheduleVersionCommandHandler(
    IRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<ScheduleVersion> versionRepository,
    IReadRepository<Registration> registrationRepository,
    SchedulingInputLoader inputLoader,
    IProgramCache programCache,
    VenueClock venueClock) : IRequestHandler<PublishScheduleVersionCommand, PublishScheduleVersionResponse>
{
    public async Task<PublishScheduleVersionResponse> Handle(PublishScheduleVersionCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var version = await versionRepository.FirstOrDefaultAsync(
            new ScheduleVersionWithItemsByIdSpec(request.VersionId), cancellationToken);
        version = ScheduleVersionAccess.EnsureInConference(version, conference.Id, request.VersionId);
        var nowUtc = venueClock.UtcNow;
        version.EnsureEditable(nowUtc);
        conference.EnsureCanSchedule(nowUtc);

        // ---------- KIỂM LẠI THEO DỮ LIỆU HIỆN TẠI (BR73) ----------
        var input = await inputLoader.LoadAsync(conference, cancellationToken);
        var model = SchedulingModel.Build(input);
        var evaluation = ScheduleEvaluator.Evaluate(model, version.Items, version.Weights);

        // Phiên thêm sau lần chạy chưa có dòng trong bản cũng là chưa xếp.
        foreach (var session in input.Sessions)
        {
            var item = version.FindScheduleItem(session.Id);
            if (item is null || !item.IsPlaced)
            {
                throw new DomainException(ScheduleErrorCodes.UnplacedSessions, "Every session must be placed before publishing.");
            }
        }

        if (evaluation.Violations.Count > 0)
        {
            throw new DomainException(ScheduleErrorCodes.ScheduleHasViolations, "The schedule still has violations.");
        }

        var previousVersion = await versionRepository.FirstOrDefaultAsync(
            new PublishedScheduleVersionByConferenceSpec(conference.Id), cancellationToken);
        var approvedAttendees = await registrationRepository.ListAsync(new ApprovedAttendeesSpec(conference.Id), cancellationToken);
        var audience = PublishAudienceCalculator.Calculate(version.Items, previousVersion?.Items, input, approvedAttendees);

        // ---------- CÔNG BỐ (BR74) ----------
        version.UpdateScore(evaluation.ToScore());

        // CSDL chỉ cho mỗi hội nghị một bản Published (unique index có lọc). Lưu một lần thì EF có thể ghi bản mới trước
        // bản cũ → trùng index; nên lưu hai lần trong một giao dịch: bản cũ rời Published trước, bản mới vào sau.
        await versionRepository.RunInTransactionAsync(
            async () =>
            {
                if (previousVersion is not null)
                {
                    previousVersion.Supersede();
                    await versionRepository.SaveChangesAsync(cancellationToken);
                }

                version.Publish(nowUtc, previousVersion?.Id);
                conference.MarkScheduled(nowUtc);

                // Các repository dùng chung một DbContext: lần lưu này ghi cả hội nghị lẫn sự kiện SchedulePublished (outbox).
                await versionRepository.SaveChangesAsync(cancellationToken);
            },
            cancellationToken);

        // Chương trình công khai đổi theo bản mới ngay, không chờ cache hết hạn.
        await programCache.RemoveAsync(conference.Id, cancellationToken);

        return new PublishScheduleVersionResponse(
            version.Id,
            conference.Status.ToString(),
            audience.ChangedSessionIds.Count,
            audience.RecipientUserIds.Count);
    }
}
