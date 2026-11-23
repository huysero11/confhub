namespace ConfHub.Domain.Sessions;

// BR30: cảnh báo phiên khó xếp lịch, chỉ hiển thị, không chặn lưu.
public static class SessionWarnings
{
    // largestRoomCapacity = null khi hội nghị chưa có phòng; longestFreeMinutes = khoảng liền dài nhất của mọi ngày.
    public static List<string> Compute(
        int durationMinutes,
        int? expectedSize,
        bool hasAcceptedSpeaker,
        int? largestRoomCapacity,
        int longestFreeMinutes)
    {
        var warnings = new List<string>();
        if (expectedSize is not null && (largestRoomCapacity is null || expectedSize > largestRoomCapacity))
        {
            warnings.Add(WarningCodes.NoRoomBigEnough);
        }

        if (durationMinutes > longestFreeMinutes)
        {
            warnings.Add(WarningCodes.NoSlotLongEnough);
        }

        if (!hasAcceptedSpeaker)
        {
            warnings.Add(WarningCodes.NoAcceptedSpeaker);
        }

        return warnings;
    }
}
