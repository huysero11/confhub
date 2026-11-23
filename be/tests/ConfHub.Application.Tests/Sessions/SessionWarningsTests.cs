using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Tests.Sessions;

public class SessionWarningsTests
{
    // Phiên đủ điều kiện xếp thì không có cảnh báo nào.
    [Fact]
    public void FitSessionHasNoWarnings()
    {
        Assert.Empty(SessionWarnings.Compute(90, 100, true, 100, 240));
    }

    // BR30: quy mô lớn hơn phòng lớn nhất, hoặc chưa có phòng nào.
    [Theory]
    [InlineData(101, 100)]
    [InlineData(10, null)]
    public void ExpectedSizeAboveLargestRoomWarns(int expectedSize, int? largestRoomCapacity)
    {
        var warnings = SessionWarnings.Compute(60, expectedSize, true, largestRoomCapacity, 240);

        Assert.Equal([WarningCodes.NoRoomBigEnough], warnings);
    }

    // Quy mô để trống thì thuật toán tự ước lượng, không xét phòng.
    [Fact]
    public void MissingExpectedSizeIgnoresRooms()
    {
        Assert.Empty(SessionWarnings.Compute(60, null, true, null, 240));
    }

    // Thời lượng dài hơn khoảng liền dài nhất; bằng nhau thì xếp được.
    [Theory]
    [InlineData(241, true)]
    [InlineData(240, false)]
    public void DurationAboveLongestFreeTimeWarns(int durationMinutes, bool isWarned)
    {
        var warnings = SessionWarnings.Compute(durationMinutes, null, true, null, 240);

        Assert.Equal(isWarned, warnings.Contains(WarningCodes.NoSlotLongEnough));
    }

    // Chưa ai nhận lời.
    [Fact]
    public void NoAcceptedSpeakerWarns()
    {
        Assert.Equal([WarningCodes.NoAcceptedSpeaker], SessionWarnings.Compute(60, null, false, null, 240));
    }
}
