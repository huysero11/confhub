using System.Collections.Concurrent;
using ConfHub.Application.Schedules;

namespace ConfHub.Api.IntegrationTests.Support;

// Thay Hangfire trong test: chỉ ghi lại bản được gửi đi; test tự chạy job bằng ExecuteScheduleRunCommand
// để biết chắc lúc nào job xong.
public sealed class RecordingScheduleRunDispatcher : IScheduleRunDispatcher
{
    private readonly ConcurrentQueue<Guid> _versionIds = new();

    public IReadOnlyCollection<Guid> VersionIds => _versionIds;

    public void Enqueue(Guid versionId)
    {
        _versionIds.Enqueue(versionId);
    }
}
