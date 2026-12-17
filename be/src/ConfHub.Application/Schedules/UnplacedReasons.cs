using System.Text.Json;
using ConfHub.Scheduling.Constraints;

namespace ConfHub.Application.Schedules;

// ScheduleItem.UnplacedReason lưu JSON "mã → số mốc bị chặn", vd {"H1":6,"H5":30} (BR67);
// phòng / ngày bị xóa ghi {"RoomRemoved":1} / {"DayRemoved":1} (BR78). Giao diện dịch theo mã.
public static class UnplacedReasons
{
    public const string RoomRemoved = "RoomRemoved";
    public const string DayRemoved = "DayRemoved";

    public static string FromBlockedSlotCountByCode(IReadOnlyDictionary<ConstraintCode, int> blockedSlotCountByCode)
    {
        var counts = new Dictionary<string, int>();
        foreach (var blocked in blockedSlotCountByCode)
        {
            counts[blocked.Key.ToString()] = blocked.Value;
        }

        return JsonSerializer.Serialize(counts);
    }

    public static string FromCode(string code)
    {
        var counts = new Dictionary<string, int> { [code] = 1 };
        return JsonSerializer.Serialize(counts);
    }

    public static Dictionary<string, int>? Parse(string? reason)
    {
        if (reason is null)
        {
            return null;
        }

        return JsonSerializer.Deserialize<Dictionary<string, int>>(reason);
    }
}
