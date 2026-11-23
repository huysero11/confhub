using ConfHub.Application.Speakers;
using ConfHub.Application.Speaking.SetMyAvailability;

namespace ConfHub.Application.Tests.Speaking;

public class SetMyAvailabilityCommandValidatorTests
{
    private readonly SetMyAvailabilityCommandValidator _validator = new();
    private readonly Guid _firstDayId = Guid.NewGuid();
    private readonly Guid _secondDayId = Guid.NewGuid();

    // Mỗi ngày một lựa chọn hợp lệ.
    [Fact]
    public void ValidInputPasses()
    {
        var days = new List<DayAvailabilityInput>
        {
            new(_firstDayId, "AllDay", []),
            new(_secondDayId, "Ranges", [new TimeRangeInput(new TimeOnly(9, 0), new TimeOnly(10, 30))])
        };

        Assert.True(_validator.Validate(Command(days)).IsValid);
    }

    // Danh sách rỗng và ngày gửi trùng bị chặn.
    [Fact]
    public void EmptyOrDuplicateDaysAreRejected()
    {
        Assert.False(_validator.Validate(Command([])).IsValid);

        var duplicateDays = new List<DayAvailabilityInput>
        {
            new(_firstDayId, "AllDay", []),
            new(_firstDayId, "Unavailable", [])
        };
        var validationResult = _validator.Validate(Command(duplicateDays));
        Assert.Contains(validationResult.Errors, failure => failure.ErrorCode == "DuplicateDay");
    }

    // Chế độ lạ, Ranges không khoảng, chế độ khác có khoảng.
    [Theory]
    [InlineData("Sometimes", 0, "InvalidMode")]
    [InlineData("Ranges", 0, "RangesRequired")]
    [InlineData("AllDay", 1, "RangesNotAllowed")]
    [InlineData("Unavailable", 1, "RangesNotAllowed")]
    public void ModeAndRangesMustMatch(string mode, int rangeCount, string errorCode)
    {
        var ranges = new List<TimeRangeInput>();
        for (var index = 0; index < rangeCount; index++)
        {
            ranges.Add(new TimeRangeInput(new TimeOnly(9, 0), new TimeOnly(10, 0)));
        }

        var validationResult = _validator.Validate(Command([new DayAvailabilityInput(_firstDayId, mode, ranges)]));
        Assert.Contains(validationResult.Errors, failure => failure.ErrorCode == errorCode);
    }

    // BR18: khoảng rảnh bước 15 phút và kết thúc sau bắt đầu.
    [Theory]
    [InlineData(9, 10, 10, 0, "QuarterHourStep")]
    [InlineData(10, 0, 9, 0, "EndNotAfterStart")]
    public void RangeTimesAreValidated(int startHour, int startMinute, int endHour, int endMinute, string errorCode)
    {
        var range = new TimeRangeInput(new TimeOnly(startHour, startMinute), new TimeOnly(endHour, endMinute));
        var validationResult = _validator.Validate(Command([new DayAvailabilityInput(_firstDayId, "Ranges", [range])]));

        Assert.Contains(validationResult.Errors, failure => failure.ErrorCode == errorCode);
    }

    private static SetMyAvailabilityCommand Command(List<DayAvailabilityInput> days)
    {
        return new SetMyAvailabilityCommand(Guid.NewGuid(), days);
    }
}
