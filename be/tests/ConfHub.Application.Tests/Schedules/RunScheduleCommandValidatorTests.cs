using ConfHub.Application.Schedules.RunSchedule;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Tests.Schedules;

public class RunScheduleCommandValidatorTests
{
    private readonly RunScheduleCommandValidator _validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("LocalSearch")]
    [InlineData("Restart")]
    [InlineData("Annealing")]
    public void AcceptsDefaultOrRunnableMethod(string? method)
    {
        var result = _validator.Validate(new RunScheduleCommand(Guid.NewGuid(), method, null));

        Assert.True(result.IsValid);
    }

    // Reschedule chỉ do "Xếp lại" tạo; tên phân biệt hoa thường.
    [Theory]
    [InlineData("Reschedule")]
    [InlineData("annealing")]
    [InlineData("M4")]
    public void RejectsOtherMethods(string method)
    {
        var result = _validator.Validate(new RunScheduleCommand(Guid.NewGuid(), method, null));

        Assert.Contains(result.Errors, error => error.ErrorCode == "ScheduleMethod");
    }

    [Fact]
    public void WeightsMustBeInRangeAndSumToOne()
    {
        Assert.True(Validate(0.7, 0.2, 0.1).IsValid);
        Assert.True(Validate(1, 0, 0).IsValid);
        Assert.Contains(Validate(0.5, 0.2, 0.1).Errors, error => error.ErrorCode == "WeightSum");
        Assert.Contains(Validate(1.2, -0.1, -0.1).Errors, error => error.ErrorCode == "WeightRange");
    }

    private FluentValidation.Results.ValidationResult Validate(double conflict, double load, double waste)
    {
        return _validator.Validate(new RunScheduleCommand(Guid.NewGuid(), null, new ScheduleWeights(conflict, load, waste)));
    }
}
