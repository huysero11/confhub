using ConfHub.Scheduling.Constraints;

namespace ConfHub.Scheduling.Solution;

/*
blockedSlotCountByCode = map lưu {mã ràng buộc, số mốc bị chặn bởi mã này}
*/
public sealed record UnplacedSession(
    int SessionId,
    IReadOnlyDictionary<ConstraintCode, int> BlockedSlotCountByCode,
    string Reason)
{
    /*
        Dictionary<ConstraintCode, int>, nghĩa là mã ràng buộc → số mốc bị mã đó chặn
        Ví dụ {H5: 4, H1: 2} đọc là "4 mốc bị H5 chặn, 2 mốc bị H1 chặn".
    */
    public static UnplacedSession Create(int sessionId, IReadOnlyDictionary<ConstraintCode, int> blockedSlotCountByCode)
    {
        ArgumentNullException.ThrowIfNull(blockedSlotCountByCode);

        var counts = new Dictionary<ConstraintCode, int>(blockedSlotCountByCode); // copy từ dictionary gốc
        if (counts.Count == 1 && counts.ContainsKey(ConstraintCode.H5))
        {
            return new UnplacedSession(sessionId, counts, $"Phiên {sessionId} không có mốc bắt đầu hợp lệ (H5).");
        }

        var reasons = new List<string>();
        foreach (var constraintCode in Enum.GetValues<ConstraintCode>())
        {
            if (counts.TryGetValue(constraintCode, out var blockedCount))
            {
                var description = constraintCode switch
                {
                    ConstraintCode.H1 => "trùng diễn giả (H1)",
                    ConstraintCode.H2 => "hết phòng (H2)",
                    ConstraintCode.H3 => "trùng phòng (H3)",
                    ConstraintCode.H4 => "phòng không đủ sức chứa (H4)",
                    _ => "mốc không hợp lệ (H5)",
                };
                reasons.Add($"{description} ở {blockedCount} mốc");
            }
        }

        return new UnplacedSession(sessionId, counts, $"Phiên {sessionId} không xếp được: {string.Join(", ", reasons)}.");
    }
}
