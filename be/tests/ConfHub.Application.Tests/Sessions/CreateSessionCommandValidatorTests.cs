using ConfHub.Application.Sessions.CreateSession;

namespace ConfHub.Application.Tests.Sessions;

public class CreateSessionCommandValidatorTests
{
    private readonly CreateSessionCommandValidator _validator = new();

    // Dữ liệu hợp lệ đi qua validator.
    [Fact]
    public void ValidInputPasses()
    {
        Assert.True(_validator.Validate(Valid()).IsValid);
    }

    // BR17: tiêu đề tiếng Anh bắt buộc.
    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void MissingTitleEnIsRejected(string? titleEn)
    {
        var failure = Assert.Single(_validator.Validate(Valid() with { TitleEn = titleEn! }).Errors);
        Assert.Equal("TitleEnLength", failure.ErrorCode);
    }

    // BR17: tóm tắt một bản thì báo thiếu ở bản còn lại.
    [Fact]
    public void AbstractNeedsBothLanguages()
    {
        var failure = Assert.Single(_validator.Validate(Valid() with { AbstractVi = "Tóm tắt" }).Errors);
        Assert.Equal("AbstractEn", failure.PropertyName);
        Assert.Equal("TranslationRequired", failure.ErrorCode);
    }

    // BR18, BR29: thời lượng 15–240 phút, bội số 15.
    [Theory]
    [InlineData(10, "DurationRange")]
    [InlineData(50, "DurationStep")]
    [InlineData(255, "DurationRange")]
    public void InvalidDurationIsRejected(int durationMinutes, string errorCode)
    {
        var validationResult = _validator.Validate(Valid() with { DurationMinutes = durationMinutes });
        Assert.Contains(validationResult.Errors, failure => failure.ErrorCode == errorCode);
    }

    // BR29: quy mô để trống được; có thì 1–10 000.
    [Theory]
    [InlineData(0, false)]
    [InlineData(10001, false)]
    [InlineData(10000, true)]
    public void ExpectedSizeMustBeInRange(int expectedSize, bool isValid)
    {
        Assert.Equal(isValid, _validator.Validate(Valid() with { ExpectedSize = expectedSize }).IsValid);
    }

    private static CreateSessionCommand Valid()
    {
        return new CreateSessionCommand(Guid.NewGuid(), "AI nông nghiệp", "AI in agriculture", null, null, null, 90, null);
    }
}
