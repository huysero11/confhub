using ConfHub.Application.PublicConferences.GetPublicConferences;

namespace ConfHub.Application.Tests.PublicConferences;

public class GetPublicConferencesQueryValidatorTests
{
    private readonly GetPublicConferencesQueryValidator _validator = new();

    // Không lọc / không tìm / 3 bộ lọc hợp lệ đều qua.
    [Theory]
    [InlineData(null, null, 1)]
    [InlineData("xanh", "upcoming", 1)]
    [InlineData("", "open", 2)]
    [InlineData(null, "past", 10000)]
    public void ValidInputPasses(string? searchText, string? filter, int page)
    {
        Assert.True(_validator.Validate(new GetPublicConferencesQuery(searchText, filter, page)).IsValid);
    }

    // Trang ngoài 1–10 000, chuỗi tìm quá dài, bộ lọc lạ bị chặn với mã riêng.
    [Theory]
    [InlineData(null, null, 0, "Page", "PageRange")]
    [InlineData(null, null, 10001, "Page", "PageRange")]
    [InlineData(null, "all", 1, "Filter", "InvalidFilter")]
    [InlineData(null, "Open", 1, "Filter", "InvalidFilter")]
    public void InvalidInputIsRejected(string? searchText, string? filter, int page, string propertyName, string errorCode)
    {
        var result = _validator.Validate(new GetPublicConferencesQuery(searchText, filter, page));
        Assert.Contains(result.Errors, failure => failure.PropertyName == propertyName && failure.ErrorCode == errorCode);
    }

    // Chuỗi tìm tối đa 100 ký tự.
    [Fact]
    public void LongSearchTextIsRejected()
    {
        var result = _validator.Validate(new GetPublicConferencesQuery(new string('x', 101), null, 1));
        Assert.Contains(result.Errors, failure => failure.PropertyName == "Q" && failure.ErrorCode == "SearchLength");
    }
}
