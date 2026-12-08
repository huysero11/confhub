using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Schedules;
using MediatR;

namespace ConfHub.Application.Schedules.FailScheduleRun;

public sealed class FailScheduleRunCommandHandler(
    IRepository<ScheduleVersion> versionRepository) : IRequestHandler<FailScheduleRunCommand>
{
    public async Task Handle(FailScheduleRunCommand request, CancellationToken cancellationToken)
    {
        var version = await versionRepository.GetByIdAsync(request.VersionId, cancellationToken);
        if (version is null || version.Status != ScheduleVersionStatus.Running)
        {
            return;
        }

        version.MarkFailed();
        await versionRepository.SaveChangesAsync(cancellationToken);
    }
}
