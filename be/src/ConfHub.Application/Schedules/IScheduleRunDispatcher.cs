namespace ConfHub.Application.Schedules;

// Gửi một lần chạy xếp lịch vào hàng đợi chạy nền (cài đặt: Hangfire ở Infrastructure — BR65).
public interface IScheduleRunDispatcher
{
    void Enqueue(Guid versionId);
}
