using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using MediatR;

namespace ConfHub.Application.Schedules.DeleteScheduleVersion;

public sealed class DeleteScheduleVersionCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<ScheduleVersion> versionRepository,
    VenueClock venueClock) : IRequestHandler<DeleteScheduleVersionCommand>
{
    public async Task Handle(DeleteScheduleVersionCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var version = await versionRepository.GetByIdAsync(request.VersionId, cancellationToken);
        if (version is null || version.ConferenceId != conference.Id)
        {
            throw new NotFoundException(nameof(ScheduleVersion), request.VersionId);
        }

        version.EnsureDeletable(venueClock.UtcNow);

        // Khóa ngoại BaseVersionId là NO ACTION: bản xếp lại từ bản này phải bỏ liên kết trước khi xóa.
        var childVersions = await versionRepository.ListAsync(new ScheduleVersionsByBaseSpec(version.Id), cancellationToken);
        foreach (var childVersion in childVersions)
        {
            childVersion.DetachBase();
        }

        await versionRepository.DeleteAsync(version, cancellationToken);
    }
}
