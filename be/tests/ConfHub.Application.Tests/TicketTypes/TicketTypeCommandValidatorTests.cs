using ConfHub.Application.TicketTypes.CreateTicketType;
using ConfHub.Application.TicketTypes.UpdateTicketType;

namespace ConfHub.Application.Tests.TicketTypes;

public class TicketTypeCommandValidatorTests
{
    private readonly CreateTicketTypeCommandValidator _createValidator = new();
    private readonly UpdateTicketTypeCommandValidator _updateValidator = new();

    // Dữ liệu hợp lệ (cả giá 0 = miễn phí) đi qua cả hai validator.
    [Theory]
    [InlineData(0)]
    [InlineData(300000)]
    [InlineData(100000000)]
    public void ValidInputPasses(int price)
    {
        var command = Valid() with { Price = price };
        Assert.True(_createValidator.Validate(command).IsValid);
        Assert.True(_updateValidator.Validate(ToUpdate(command)).IsValid);
    }

    // BR17: tên tiếng Việt và tiếng Anh đều bắt buộc, tối đa 100 ký tự.
    [Fact]
    public void NamesAreRequiredAndLimited()
    {
        AssertError(Valid() with { NameVi = " " }, "NameVi", "NameViLength");
        AssertError(Valid() with { NameEn = string.Empty }, "NameEn", "NameEnLength");
        AssertError(Valid() with { NameEn = new string('a', 101) }, "NameEn", "NameEnLength");
    }

    // BR43: giá 0–100 000 000, số nguyên đồng.
    [Fact]
    public void PriceMustBeWholeAndInRange()
    {
        AssertError(Valid() with { Price = -1m }, "Price", "PriceRange");
        AssertError(Valid() with { Price = 100_000_001m }, "Price", "PriceRange");
        AssertError(Valid() with { Price = 1.5m }, "Price", "PriceWhole");
    }

    // BR43: số vé 1–10 000.
    [Theory]
    [InlineData(0)]
    [InlineData(10001)]
    public void QuotaMustBeInRange(int quota)
    {
        AssertError(Valid() with { Quota = quota }, "Quota", "QuotaRange");
    }

    private static UpdateTicketTypeCommand ToUpdate(CreateTicketTypeCommand command)
    {
        return new UpdateTicketTypeCommand(
            command.ConferenceId,
            Guid.NewGuid(),
            command.NameVi,
            command.NameEn,
            command.Price,
            command.Quota);
    }

    private static CreateTicketTypeCommand Valid()
    {
        return new CreateTicketTypeCommand(Guid.NewGuid(), "Vé thường", "Regular ticket", 300_000m, 250);
    }

    // Helper của các test (cùng lớp): Lỗi phải có ở cả validator thêm lẫn sửa.
    private void AssertError(CreateTicketTypeCommand command, string propertyName, string errorCode)
    {
        var createResult = _createValidator.Validate(command);
        Assert.Contains(createResult.Errors, failure => failure.PropertyName == propertyName && failure.ErrorCode == errorCode);

        var updateResult = _updateValidator.Validate(ToUpdate(command));
        Assert.Contains(updateResult.Errors, failure => failure.PropertyName == propertyName && failure.ErrorCode == errorCode);
    }
}
